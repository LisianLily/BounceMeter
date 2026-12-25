using System.Globalization;

namespace BounceMeter
{
    internal enum LanguageMode { System, Chinese, English }

    // Both translations ship in the standalone EXE. Keep the option order
    // identical across languages so changing language never changes a setting.
    internal sealed class UiText
    {
        public static readonly UiText Chinese = new UiText(true);
        public static readonly UiText English = new UiText(false);

        public readonly CultureInfo Culture;
        public readonly string[] Sounds, Themes, Languages;
        public readonly string Beats, Tempo, Tap, Pinned, Unpinned, NoAudio, ReadError;
        public readonly string Presets, Done, Save, Update, Saved, Updated, Edit, Cancel, Delete, ConfirmDelete;
        public readonly string EmptyTitle, EmptyHint, SaveTitle, UpdateTitle, RenameTitle, NameLabel;
        public readonly string CloseToTray, ShowWindow, Start, Stop, Exit, TrayUnavailable;

        UiText(bool zh)
        {
            Culture = CultureInfo.GetCultureInfo(zh ? "zh-CN" : "en-US");
            Sounds = zh ? new[] { "木鱼", "滴答", "鼓棒" } : new[] { "Woodblocks", "Click", "Sticks" };
            Themes = zh ? new[] { "跟随系统", "浅色", "深色" } : new[] { "System", "Light", "Dark" };
            Languages = new[] { Themes[0], "简体中文", "English" };
            Beats = zh ? "拍数" : "BEATS";
            Tempo = zh ? "速度标记" : "TEMPO";
            Tap = zh ? "敲击测速" : "TAP";
            Pinned = zh ? "已置顶" : "Always on top enabled";
            Unpinned = zh ? "已取消置顶" : "Always on top disabled";
            NoAudio = zh ? "音频不可用 · 仅显示节拍" : "No audio · Visual beats only";
            ReadError = zh ? "无法读取设置" : "Could not load settings";
            Presets = zh ? "节拍预设" : "Presets";
            Done = zh ? "完成" : "Done";
            Save = zh ? "保存" : "Save";
            Update = zh ? "更新" : "Update";
            Saved = zh ? "已保存" : "Saved";
            Updated = zh ? "已更新" : "Updated";
            Edit = zh ? "编辑" : "Edit";
            Cancel = zh ? "取消" : "Cancel";
            Delete = zh ? "删除" : "Delete";
            ConfirmDelete = zh ? "删除预设？" : "Delete preset?";
            EmptyTitle = zh ? "还没有预设" : "No presets yet";
            EmptyHint = zh ? "点击上方“保存”，下次一键调用" : "Tap Save to keep this rhythm for later.";
            SaveTitle = zh ? "保存节拍" : "Save preset";
            UpdateTitle = zh ? "更新节拍" : "Update preset";
            RenameTitle = zh ? "重命名预设" : "Rename preset";
            NameLabel = zh ? "预设名称" : "Preset name";
            CloseToTray = zh ? "关闭时保留到托盘" : "Keep in tray on close";
            ShowWindow = zh ? "打开 BounceMeter" : "Open BounceMeter";
            Start = zh ? "开始播放" : "Play";
            Stop = zh ? "停止播放" : "Stop";
            Exit = zh ? "退出" : "Exit";
            TrayUnavailable = zh ? "托盘不可用，已保留窗口" : "System tray unavailable";
        }

        public string BeatCount(string beats)
        {
            return beats + (this == Chinese ? " 拍" : beats == "1" ? " beat" : " beats");
        }

        public string DefaultName(string beats, string bpm)
        {
            return BeatCount(beats) + (this == Chinese ? " " : " · ") + bpm + " BPM";
        }
    }
}
