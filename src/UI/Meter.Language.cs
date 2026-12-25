using System.Runtime.InteropServices;
using System.Windows.Markup;

namespace BounceMeter
{
    internal sealed partial class Meter
    {
        LanguageMode languageMode;
        UiText ui;

        [DllImport("kernel32.dll")]
        static extern ushort GetUserDefaultUILanguage();

        static UiText ResolveLanguage(LanguageMode mode, ushort windowsLanguage)
        {
            // The low ten bits of a Windows LANGID identify the primary language.
            // Match every Chinese display language, regardless of region or keyboard.
            bool chinese = mode == LanguageMode.Chinese ||
                (mode == LanguageMode.System && (windowsLanguage & 0x03ff) == 0x04);
            return chinese ? UiText.Chinese : UiText.English;
        }

        void SetLanguage(LanguageMode mode, ushort? windowsLanguage = null)
        {
            var next = ResolveLanguage(mode, windowsLanguage ?? GetUserDefaultUILanguage());
            if (languageMode == mode && ui == next) return;
            languageMode = mode;
            if (ui != next)
            {
                ui = next;
                Host.Language = XmlLanguage.GetLanguage(ui.Culture.Name);
                labels.Clear();
                until = 0;
                if (nameOverlay != null) RefreshNameEditor();
            }
            // The selected segment can change even if the translation stays the same.
            InvalidateVisual();
        }

        void FollowWindowsLanguage()
        {
            if (languageMode == LanguageMode.System)
                SetLanguage(languageMode);
        }
    }
}
