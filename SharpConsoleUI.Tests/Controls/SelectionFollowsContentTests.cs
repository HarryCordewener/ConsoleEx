// -----------------------------------------------------------------------
// ConsoleEx - A simple console window system for .NET Core
//
// Author: Nikolaos Protopapas
// Email: nikolaos.protopapas@gmail.com
// License: MIT
// -----------------------------------------------------------------------

using SharpConsoleUI.Controls;
using SharpConsoleUI.Drivers;
using SharpConsoleUI.Events;
using SharpConsoleUI.Layout;
using SharpConsoleUI.Tests.Infrastructure;
using Xunit;
using Color = SharpConsoleUI.Color;

namespace SharpConsoleUI.Tests.Controls;

/// <summary>
/// Ctrl+A in the editor takes the window's one selection, as every other way of selecting there
/// does; and replacing a markup control's content drops a selection that no longer covers what
/// was selected, as appending already did.
/// </summary>
public class SelectionFollowsContentTests
{
	private static MouseEventArgs Mouse(int x, int y, params MouseFlags[] flags)
	{
		var p = new System.Drawing.Point(x, y);
		return new MouseEventArgs(flags.ToList(), p, p, p);
	}

	private static void Paint(MarkupControl control)
	{
		var buffer = new CharacterBuffer(45, 15);
		var bounds = new LayoutRect(0, 0, 40, 10);
		control.PaintDOM(buffer, bounds, bounds, Color.White, Color.Black);
	}

	private static MarkupControl Selected(string line)
	{
		var markup = new MarkupControl(new List<string> { line }) { EnableSelection = true };
		Paint(markup);
		markup.ProcessMouseEvent(Mouse(0, 0, MouseFlags.Button1Pressed));
		markup.ProcessMouseEvent(Mouse(4, 0, MouseFlags.Button1Dragged));
		markup.ProcessMouseEvent(Mouse(4, 0, MouseFlags.Button1Released));
		Assert.True(markup.HasSelection);
		return markup;
	}

	private static readonly ConsoleKeyInfo CtrlA = new('\u0001', ConsoleKey.A, shift: false, alt: false, control: true);

	[Fact]
	public void CtrlA_TakesTheWindowsSelection()
	{
		var system = TestWindowSystemBuilder.CreateTestSystem();
		var window = new Window(system) { Width = 80, Height = 25 };
		var editor = new MultilineEditControl { Content = "hello world", IsEditing = true };
		var markup = new MarkupControl(new List<string> { "AAAA BBBB" }) { EnableSelection = true };
		window.AddControl(editor);
		window.AddControl(markup);
		Paint(markup);
		markup.ProcessMouseEvent(Mouse(0, 0, MouseFlags.Button1Pressed));
		markup.ProcessMouseEvent(Mouse(4, 0, MouseFlags.Button1Dragged));
		Assert.Same(markup, window.SelectionManager.ActiveSelection);

		Assert.True(editor.ProcessKey(CtrlA));

		// Before: the editor showed everything selected while the window still pointed at the
		// markup control, so Copy handed over "AAAA" instead.
		Assert.True(editor.HasSelection);
		Assert.False(markup.HasSelection);
		Assert.Same(editor, window.SelectionManager.ActiveSelection);
		Assert.Equal("hello world", window.SelectionManager.GetSelectedText());
	}

	[Fact]
	public void CtrlA_RaisesSelectionChanged()
	{
		var editor = new MultilineEditControl { Content = "one\ntwo", IsEditing = true };
		string? said = null;
		editor.SelectionChanged += (_, text) => said = text;

		editor.ProcessKey(CtrlA);

		Assert.Equal("one\ntwo", said);
	}

	[Fact]
	public void SetContent_WithNewLines_DropsTheSelection()
	{
		var markup = Selected("Hello World");

		markup.SetContent(new List<string> { "Goodbye all" });

		Assert.False(markup.HasSelection);
		Assert.Equal(string.Empty, markup.GetSelectedText());
	}

	[Fact]
	public void SetContent_WithTheSameLines_KeepsTheSelection()
	{
		var markup = Selected("Hello World");

		markup.SetContent(new List<string> { "Hello World" });

		Assert.True(markup.HasSelection);
	}

	[Fact]
	public void SettingText_DropsTheSelection()
	{
		var markup = Selected("Hello World");

		markup.Text = "Goodbye all";

		Assert.False(markup.HasSelection);
	}

	[Fact]
	public void SetContent_RaisesSelectionChangedWhenItDrops()
	{
		var markup = Selected("Hello World");
		string? said = null;
		markup.SelectionChanged += (_, text) => said = text;

		markup.SetContent(new List<string> { "Goodbye all" });

		Assert.Equal(string.Empty, said);
	}
}
