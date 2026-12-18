// -----------------------------------------------------------------------
// ConsoleEx - A simple console window system for .NET Core
//
// Author: Nikolaos Protopapas
// Email: nikolaos.protopapas@gmail.com
// License: MIT
// -----------------------------------------------------------------------

using SharpConsoleUI;
using SharpConsoleUI.Controls;
using SharpConsoleUI.Helpers;
using SharpConsoleUI.Tests.Infrastructure;
using Xunit;

namespace SharpConsoleUI.Tests.InputHandling;

/// <summary>
/// <see cref="ConsoleWindowSystem.Clipboard"/>: the built-in controls copy, cut and paste through the
/// clipboard the system is given.
/// </summary>
[Collection("EnvSerial")]
public class InjectableClipboardTests
{
	private sealed class FakeClipboard : IClipboard
	{
		public List<string> Copies { get; } = new();
		public bool Accepts { get; set; } = true;
		public string? Holding { get; set; }

		public bool SetText(string text)
		{
			if (!Accepts) return false;
			Copies.Add(text);
			Holding = text;
			return true;
		}

		public string? GetText() => Holding;
	}

	private static readonly ConsoleKeyInfo CtrlC = new('\u0003', ConsoleKey.C, false, false, true);
	private static readonly ConsoleKeyInfo CtrlX = new('\u0018', ConsoleKey.X, false, false, true);
	private static readonly ConsoleKeyInfo CtrlV = new('\u0016', ConsoleKey.V, false, false, true);

	private static (ConsoleWindowSystem System, Window Window, MultilineEditControl Editor, FakeClipboard Clipboard) Editor(string text)
	{
		var system = TestWindowSystemBuilder.CreateTestSystem();
		var clipboard = new FakeClipboard();
		system.Clipboard = clipboard;
		var window = new Window(system);
		var editor = new MultilineEditControl(text);
		window.AddControl(editor);
		system.WindowStateService.AddWindow(window);
		window.FocusManager.SetFocus(editor, FocusReason.Programmatic);
		editor.IsEditing = true;
		return (system, window, editor, clipboard);
	}

	[Fact]
	public void The_default_is_the_system_clipboard()
	{
		var system = TestWindowSystemBuilder.CreateTestSystem();

		Assert.Same(SystemClipboard.Instance, system.Clipboard);
	}

	[Fact]
	public void The_editors_copy_goes_to_the_given_clipboard_and_leaves_the_system_one_alone()
	{
		ClipboardHelper.ForceBackendForTests(ClipboardBackend.InternalFallback);
		ClipboardHelper.SetText("what the developer copied");
		var (_, window, editor, clipboard) = Editor("hello world");
		editor.SelectRange(0, 0, 0, 5);

		window.EventDispatcher!.ProcessInput(CtrlC);

		Assert.Equal(new[] { "hello" }, clipboard.Copies);
		Assert.Equal("what the developer copied", ClipboardHelper.GetText());
	}

	[Fact]
	public void The_editors_cut_deletes_what_the_clipboard_took()
	{
		var (_, window, editor, clipboard) = Editor("hello world");
		editor.SelectRange(0, 0, 0, 6);

		window.EventDispatcher!.ProcessInput(CtrlX);

		Assert.Equal(new[] { "hello " }, clipboard.Copies);
		Assert.Equal("world", editor.GetContent());
	}

	[Fact]
	public void A_cut_the_clipboard_refuses_deletes_nothing()
	{
		var (_, window, editor, clipboard) = Editor("hello world");
		clipboard.Accepts = false;
		editor.SelectRange(0, 0, 0, 6);

		window.EventDispatcher!.ProcessInput(CtrlX);

		Assert.Empty(clipboard.Copies);
		Assert.Equal("hello world", editor.GetContent());
	}

	[Fact]
	public void Ctrl_V_pastes_from_the_given_clipboard()
	{
		var (_, window, editor, clipboard) = Editor("");
		clipboard.Holding = "from the app";

		window.EventDispatcher!.ProcessInput(CtrlV);

		Assert.Equal("from the app", editor.GetContent());
	}

	[Fact]
	public void A_markup_controls_copy_goes_to_the_given_clipboard()
	{
		var system = TestWindowSystemBuilder.CreateTestSystem();
		var clipboard = new FakeClipboard();
		system.Clipboard = clipboard;
		var window = new Window(system);
		var markup = new MarkupControl(new List<string> { "Some [bold]text[/]" });
		window.AddControl(markup);
		system.WindowStateService.AddWindow(window);

		Assert.True(markup.CopyToClipboard());

		Assert.Equal(new[] { "Some text" }, clipboard.Copies);
	}

	[Fact]
	public void A_markup_controls_copy_reports_a_refusal()
	{
		var system = TestWindowSystemBuilder.CreateTestSystem();
		system.Clipboard = new FakeClipboard { Accepts = false };
		var window = new Window(system);
		var markup = new MarkupControl(new List<string> { "Some text" });
		window.AddControl(markup);
		system.WindowStateService.AddWindow(window);

		Assert.False(markup.CopyToClipboard());
	}
}
