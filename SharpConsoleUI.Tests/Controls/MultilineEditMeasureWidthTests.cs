// -----------------------------------------------------------------------
// ConsoleEx - A simple console window system for .NET Core
//
// Author: Nikolaos Protopapas
// Email: nikolaos.protopapas@gmail.com
// License: MIT
// -----------------------------------------------------------------------

using System.Text;
using SharpConsoleUI.Controls;
using SharpConsoleUI.Layout;
using Xunit;
using Color = SharpConsoleUI.Color;

namespace SharpConsoleUI.Tests.Controls;

/// <summary>
/// Wrapping is decided at the width the editor is about to get, not the width it was last painted at,
/// and a viewport that grows scrolls back over the rows it can now show.
/// </summary>
public class MultilineEditMeasureWidthTests
{
	private static CharacterBuffer Paint(MultilineEditControl editor, int width, int height)
	{
		var buffer = new CharacterBuffer(width + 2, height + 2);
		var bounds = new LayoutRect(0, 0, width, height);
		editor.PaintDOM(buffer, bounds, bounds, Color.White, Color.Black);
		return buffer;
	}

	[Fact]
	public void GetWrappedLineCount_AnswersForTheWidthAsked()
	{
		var editor = new MultilineEditControl { WrapMode = WrapMode.Wrap, Content = "abcdefghijkl" };

		Assert.Equal(3, editor.GetWrappedLineCount(4));
		Assert.Equal(1, editor.GetWrappedLineCount(12));
		Assert.Equal(12, editor.GetWrappedLineCount(0)); // below 1 is 1
	}

	[Fact]
	public void GetWrappedLineCount_IsNotTheLastPaintsWidth()
	{
		var editor = new MultilineEditControl { WrapMode = WrapMode.Wrap, Content = "abcdefghijkl", ViewportHeight = 3 };
		Paint(editor, 40, 3);

		// GetLogicalContentSize answers at the painted width; the new method at the width asked.
		Assert.Equal(1, editor.GetLogicalContentSize().Height);
		Assert.Equal(3, editor.GetWrappedLineCount(4));
	}

	[Fact]
	public void GetWrappedLineCount_FollowsAnEdit()
	{
		var editor = new MultilineEditControl { WrapMode = WrapMode.Wrap, Content = "abcd" };
		Assert.Equal(1, editor.GetWrappedLineCount(4));

		editor.Content = "abcdefgh";

		Assert.Equal(2, editor.GetWrappedLineCount(4));
	}

	[Fact]
	public void GetWrappedLineCount_WithoutWrapping_IsTheLineCount()
	{
		var editor = new MultilineEditControl { WrapMode = WrapMode.NoWrap, Content = "abcdefgh\nij" };

		Assert.Equal(2, editor.GetWrappedLineCount(3));
	}

	[Fact]
	public void Paint_AfterANarrowingResize_DecidesTheScrollbarAtTheNewWidth()
	{
		var editor = new MultilineEditControl
		{
			WrapMode = WrapMode.Wrap,
			Content = "abcdefghijklmnopqrstuvwxy",
			ViewportHeight = 2,
		};

		// Wide: one row, no scrollbar.
		Paint(editor, 40, 2);

		// Narrow: 25 characters at 10 columns is three rows in a two-row viewport, so the
		// scrollbar takes the last column. Decided at the old width, it was left out, and the
		// tenth character sat where the scrollbar belongs.
		var buffer = Paint(editor, 10, 2);

		Assert.NotEqual(new Rune('j'), buffer.GetCell(9, 0).Character);
		Assert.Equal(new Rune('i'), buffer.GetCell(8, 0).Character);
	}

	[Fact]
	public void Paint_AfterTheViewportGrows_ScrollsBackOverTheRowsItCanShow()
	{
		var editor = new MultilineEditControl
		{
			WrapMode = WrapMode.Wrap,
			Content = "1\n2\n3\n4\n5",
			ViewportHeight = 1,
			VerticalScrollbarVisibility = ScrollbarVisibility.Never,
		};
		editor.SetCursorForTest(charX: 1, lineY: 4);
		Paint(editor, 10, 1);
		Assert.Equal(4, editor.VerticalScrollOffset);

		editor.ViewportHeight = 5;
		var buffer = Paint(editor, 10, 5);

		// The caret was still in view at offset 4, so nothing scrolled back: the editor showed
		// "5" and four blank rows while "1" to "4" were hidden above.
		Assert.Equal(0, editor.VerticalScrollOffset);
		Assert.Equal(new Rune('1'), buffer.GetCell(0, 0).Character);
		Assert.Equal(new Rune('5'), buffer.GetCell(0, 4).Character);
	}

	[Fact]
	public void Paint_AfterTheViewportGrowsPartway_KeepsTheLastRowAtTheBottom()
	{
		var editor = new MultilineEditControl
		{
			WrapMode = WrapMode.Wrap,
			Content = "1\n2\n3\n4\n5",
			ViewportHeight = 1,
			VerticalScrollbarVisibility = ScrollbarVisibility.Never,
		};
		editor.SetCursorForTest(charX: 1, lineY: 4);
		Paint(editor, 10, 1);

		editor.ViewportHeight = 3;
		Paint(editor, 10, 3);

		Assert.Equal(2, editor.VerticalScrollOffset);
	}
}
