// -----------------------------------------------------------------------
// ConsoleEx - A simple console window system for .NET Core
//
// Author: Nikolaos Protopapas
// Email: nikolaos.protopapas@gmail.com
// License: MIT
// -----------------------------------------------------------------------

namespace SharpConsoleUI.Helpers
{
	/// <summary>
	/// Where the built-in controls' copy, cut and paste go.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Set <see cref="ConsoleWindowSystem.Clipboard"/> to replace it for every control the system hosts:
	/// a test can capture copies without touching the developer's clipboard, and an application that
	/// keeps its own clipboard (one that also reaches a remote session, or keeps a history) gets the
	/// editor's Ctrl+C, Ctrl+X and Ctrl+V through it. The default is <see cref="SystemClipboard"/>, which
	/// is what the controls used before this existed.
	/// </para>
	/// </remarks>
	public interface IClipboard
	{
		/// <summary>Puts <paramref name="text"/> on the clipboard.</summary>
		/// <returns><c>true</c> if the clipboard took it. A cut deletes the text only when this is true,
		/// so a clipboard that refuses never loses what was selected.</returns>
		bool SetText(string text);

		/// <summary>The clipboard's text, or <c>null</c> when there is none or it cannot be read.</summary>
		/// <remarks>Called on the UI thread for a paste, so it should not block.</remarks>
		string? GetText();
	}

	/// <summary>
	/// The system clipboard, through <see cref="ClipboardHelper"/> (OSC 52, the platform's tool, or an
	/// in-process buffer).
	/// </summary>
	public sealed class SystemClipboard : IClipboard
	{
		/// <summary>The one instance.</summary>
		public static SystemClipboard Instance { get; } = new();

		private SystemClipboard() { }

		/// <inheritdoc />
		public bool SetText(string text)
		{
			ClipboardHelper.SetText(text);
			return true;
		}

		/// <inheritdoc />
		/// <remarks>Reads with <see cref="ClipboardHelper.GetTextWithTimeout"/>, so a slow platform tool
		/// cannot stall the UI thread.</remarks>
		public string? GetText() => ClipboardHelper.GetTextWithTimeout();
	}
}
