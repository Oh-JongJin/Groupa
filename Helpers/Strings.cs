using System.Collections.Generic;
using System.Globalization;

namespace JumpListLauncher.Helpers;

public static class Strings
{
    internal static readonly Dictionary<string, string> Ko = new()
    {
        ["Settings"]       = "그룹 설정",
        ["Close"]          = "닫기",
        ["EditorTitle"]    = "그룹 설정",
        ["GroupName"]      = "그룹 이름",
        ["AppList"]        = "등록된 앱 목록",
        ["AddApp"]         = "앱 추가",
        ["Add"]            = "추가",
        ["AddMenuApp"]     = "앱 또는 파일…",
        ["AddMenuFolder"]  = "폴더…",
        ["AddMenuUrl"]     = "URL…",
        ["DropHint"]       = "끌어다 놓아 추가 · 끌어서 순서 변경",
        ["AddFolder"]      = "폴더 추가",
        ["AddUrl"]         = "URL 추가",
        ["UrlInputTitle"]  = "URL 입력",
        ["UrlInputPrompt"] = "URL을 입력하세요 (https://...)",
        ["Remove"]         = "삭제",
        ["MoveUp"]         = "위로 이동",
        ["MoveDown"]       = "아래로 이동",
        ["Save"]           = "저장",
        ["Cancel"]         = "취소",
        ["ErrorLoad"]      = "설정 불러오기 실패",
        ["ErrorLaunch"]    = "실행 실패",
        ["Error"]          = "오류",
        ["Preferences"]    = "환경 설정",
        ["ThemeLabel"]     = "테마",
        ["ThemeSystem"]    = "시스템 설정",
        ["ThemeDark"]      = "다크",
        ["ThemeLight"]     = "라이트",
        ["LanguageLabel"]  = "언어",
        ["LangSystem"]     = "시스템 설정",
        ["LangKorean"]     = "한국어",
        ["LangEnglish"]    = "English",
        ["HotkeyEnabled"]  = "글로벌 단축키",
        ["StartWithWindows"] = "Windows 시작 시 실행",
        ["StartWithWindowsNeedsBackground"] = "백그라운드 실행이 켜져 있을 때만 사용할 수 있습니다.",
        ["StartWithWindowsFailed"] = "Windows 시작 프로그램에 Groupa를 등록하지 못했습니다.",
        ["HotkeyRiskTyping"] = "이 조합({0})은 글자 입력이나 텍스트 선택에 쓰입니다.\n단축키로 등록하면 모든 프로그램에서 이 입력이 막힙니다.\nCtrl 또는 Alt를 함께 쓰는 조합을 권장합니다.",
        ["HotkeyRiskCommon"] = "이 조합({0})은 Windows나 다른 프로그램에서 널리 쓰는 단축키입니다.\n단축키로 등록하면 Groupa가 실행 중인 동안 원래 기능을 쓸 수 없습니다.",
        ["HotkeyUnavailable"] = "이 조합은 지금 등록할 수 없습니다. 다른 프로그램이나 Windows가 이미 사용하고 있습니다.",
        ["HotkeyNeedsModifier"] = "글자나 숫자만으로는 단축키가 되지 않습니다. Ctrl이나 Alt와 함께 누르세요.",
        ["HotkeyNoWinKey"] = "Win 키는 단축키에 쓸 수 없습니다. Windows가 쓰는 키입니다. Ctrl이나 Alt와 함께 누르세요.",
        ["HotkeyUnavailableSave"] = "{0} 조합은 다른 프로그램이나 Windows가 이미 사용하고 있어 단축키로 등록할 수 없습니다.\n다른 조합을 선택하세요.",
        ["HotkeyFailedNotice"] = "단축키({0})를 등록하지 못했습니다. 다른 프로그램이 이미 사용하고 있습니다.\n이 알림을 누르면 환경 설정에서 다른 조합으로 바꿀 수 있습니다.",
        ["HotkeyFailedTrayTip"] = "단축키 {0} 등록 실패",
        ["RecoveredNotice"] = "Groupa에 예기치 못한 오류가 생겨 자동으로 다시 시작했습니다.\n이 알림을 누르면 오류 기록(error.log)이 있는 폴더가 열립니다.",
        ["BackgroundEnabled"] = "백그라운드 실행 (팝업이 더 빨리 열림)",
        ["BackgroundLockedHint"] = "글로벌 단축키는 Groupa가 백그라운드에서 실행 중일 때만 동작하므로,\n단축키를 사용하는 동안에는 백그라운드 실행이 항상 켜져 있습니다.",
        ["HotkeyLabel"]    = "단축키",
        ["HotkeyHint"]     = "클릭 후 원하는 키 조합을 누르세요",
        ["PopupPositionLabel"] = "팝업 위치",
        ["PopupPositionTaskbar"] = "작업 표시줄 아이콘 위",
        ["PopupPositionCursor"] = "마우스 커서 위치",
        ["BackgroundOffNotice"] = "백그라운드 실행을 끄면 Groupa가 종료되고, 트레이 아이콘도 사라집니다.\n이후에는 작업 표시줄에 고정한 Groupa 아이콘을 눌러 실행하세요.",
        ["BackgroundOffNotPinned"] = "지금은 Groupa가 작업 표시줄에 고정되어 있지 않습니다. 종료된 뒤에는 Groupa.exe를 직접 실행해야 합니다.",
        ["AddGroup"]       = "그룹 추가",
        ["DeleteGroup"]    = "그룹 삭제",
        ["GroupLabel"]     = "그룹",
        ["ConfirmDeleteGroup"] = "그룹 '{0}'을(를) 삭제하시겠습니까?",
        ["Confirm"]        = "확인",
        ["OK"]             = "확인",
        ["Yes"]            = "예",
        ["No"]             = "아니요",
        ["RenameHint"]     = "Enter 저장 · Esc 취소 · 비우면 자동 이름",
        ["Rename"]         = "이름 변경",
        ["EmptyGroup"]     = "이 그룹에 등록된 앱이 없습니다.",
        ["Search"]         = "검색",
        ["SearchClear"]    = "검색 지우기",
        ["SearchNoMatch"]  = "일치하는 앱이 없습니다.",
        ["ItemRemoved"]    = "'{0}' 삭제됨",
        ["Undo"]           = "실행 취소",
        ["UpdateCheckEnabled"] = "업데이트 자동 확인",
        ["UpdateButton"]   = "v{0} 업데이트",
        ["UpdateCheckNow"] = "업데이트 확인",
        ["UpdateChecking"] = "확인 중…",
        ["UpdateUpToDate"] = "최신 버전을 사용하고 있습니다.",
        ["UpdateCheckFailed"] = "업데이트를 확인하지 못했습니다. 인터넷 연결을 확인하고 잠시 후 다시 시도해 주세요.",
        ["UpdateFound"]    = "새 버전(v{0})이 있습니다. 버튼을 누르면 내려받아 교체한 뒤 Groupa를 다시 시작합니다.",
        ["UpdateButtonTip"] = "새 버전이 있습니다.\n누르면 내려받아 교체한 뒤 Groupa를 다시 시작합니다.",
        ["UpdateTitle"]    = "Groupa 업데이트",
        ["UpdateHeading"]  = "Groupa v{0} 업데이트",
        ["UpdateDownloading"] = "새 버전을 내려받는 중…",
        ["UpdateCancelling"] = "취소하는 중…",
        ["UpdateRestarting"] = "업데이트했습니다. Groupa를 다시 시작합니다…",
        ["UpdateErrDownload"] = "새 버전을 내려받지 못했습니다. 인터넷 연결을 확인해 주세요.",
        ["UpdateErrVerify"] = "내려받은 파일이 올바르지 않아 설치하지 않았습니다.",
        ["UpdateErrWrite"] = "Groupa가 있는 폴더의 파일을 바꿀 수 없습니다.",
        ["UpdateErrOther"] = "업데이트하지 못했습니다.",
        ["UpdateManualHint"] = "지금 버전은 그대로 사용할 수 있습니다.",
        ["UpdateOpenReleasePage"] = "릴리스 페이지 열기",
    };

    internal static readonly Dictionary<string, string> En = new()
    {
        ["Settings"]       = "Group Settings",
        ["Close"]          = "Close",
        ["EditorTitle"]    = "Group Settings",
        ["GroupName"]      = "Group Name",
        ["AppList"]        = "Registered Apps",
        ["AddApp"]         = "Add App",
        ["Add"]            = "Add",
        ["AddMenuApp"]     = "App or file…",
        ["AddMenuFolder"]  = "Folder…",
        ["AddMenuUrl"]     = "URL…",
        ["DropHint"]       = "Drop files to add · drag to reorder",
        ["AddFolder"]      = "Add Folder",
        ["AddUrl"]         = "Add URL",
        ["UrlInputTitle"]  = "Enter URL",
        ["UrlInputPrompt"] = "Enter URL (https://...)",
        ["Remove"]         = "Remove",
        ["MoveUp"]         = "Move up",
        ["MoveDown"]       = "Move down",
        ["Save"]           = "Save",
        ["Cancel"]         = "Cancel",
        ["ErrorLoad"]      = "Failed to load config",
        ["ErrorLaunch"]    = "Failed to launch",
        ["Error"]          = "Error",
        ["Preferences"]    = "Preferences",
        ["ThemeLabel"]     = "Theme",
        ["ThemeSystem"]    = "System",
        ["ThemeDark"]      = "Dark",
        ["ThemeLight"]     = "Light",
        ["LanguageLabel"]  = "Language",
        ["LangSystem"]     = "System",
        ["LangKorean"]     = "한국어",
        ["LangEnglish"]    = "English",
        ["HotkeyEnabled"]  = "Global Hotkey",
        ["StartWithWindows"] = "Start with Windows",
        ["StartWithWindowsNeedsBackground"] = "Available only while Run in background is on.",
        ["StartWithWindowsFailed"] = "Groupa could not be added to the Windows startup programs.",
        ["HotkeyRiskTyping"] = "This combination ({0}) is used for typing or selecting text.\nAs a hotkey it stops that input from working in every program.\nA combination with Ctrl or Alt is recommended.",
        ["HotkeyRiskCommon"] = "This combination ({0}) is a shortcut widely used by Windows and other programs.\nAs a hotkey it stops working there while Groupa is running.",
        ["HotkeyUnavailable"] = "This combination can't be registered right now. Another program or Windows already uses it.",
        ["HotkeyNeedsModifier"] = "A key on its own can't be the hotkey. Hold Ctrl or Alt with it.",
        ["HotkeyNoWinKey"] = "The Win key can't be part of the hotkey: Windows keeps it for itself. Hold Ctrl or Alt with the key.",
        ["HotkeyUnavailableSave"] = "{0} is already used by another program or by Windows, so it can't be registered as the hotkey.\nChoose another combination.",
        ["HotkeyFailedNotice"] = "The hotkey ({0}) could not be registered. Another program already uses it.\nClick this notification to choose another combination in the preferences.",
        ["HotkeyFailedTrayTip"] = "hotkey {0} not registered",
        ["RecoveredNotice"] = "Groupa ran into an unexpected error and restarted itself.\nClick this notification to open the folder with the error log (error.log).",
        ["BackgroundEnabled"] = "Run in background (popup opens faster)",
        ["BackgroundLockedHint"] = "The global hotkey only works while Groupa runs in the background,\nso background mode stays on while the hotkey is enabled.",
        ["HotkeyLabel"]    = "Hotkey",
        ["HotkeyHint"]     = "Click and press desired key combination",
        ["PopupPositionLabel"] = "Popup position",
        ["PopupPositionTaskbar"] = "Above taskbar icon",
        ["PopupPositionCursor"] = "At mouse cursor",
        ["BackgroundOffNotice"] = "Turning off background mode makes Groupa exit, and its tray icon will disappear.\nAfter that, start Groupa from its pinned taskbar icon.",
        ["BackgroundOffNotPinned"] = "Groupa is not pinned to the taskbar right now. Once it exits, you will need to run Groupa.exe yourself.",
        ["AddGroup"]       = "Add Group",
        ["DeleteGroup"]    = "Delete Group",
        ["GroupLabel"]     = "Group",
        ["ConfirmDeleteGroup"] = "Delete group '{0}'?",
        ["Confirm"]        = "Confirm",
        ["OK"]             = "OK",
        ["Yes"]            = "Yes",
        ["No"]             = "No",
        ["RenameHint"]     = "Enter saves · Esc cancels · empty = automatic name",
        ["Rename"]         = "Rename",
        ["EmptyGroup"]     = "No apps in this group yet.",
        ["Search"]         = "Search",
        ["SearchClear"]    = "Clear search",
        ["SearchNoMatch"]  = "No matching apps.",
        ["ItemRemoved"]    = "Removed '{0}'",
        ["Undo"]           = "Undo",
        ["UpdateCheckEnabled"] = "Check for updates automatically",
        ["UpdateButton"]   = "Update to v{0}",
        ["UpdateCheckNow"] = "Check now",
        ["UpdateChecking"] = "Checking…",
        ["UpdateUpToDate"] = "You're using the latest version.",
        ["UpdateCheckFailed"] = "Could not check for updates. Check your internet connection and try again later.",
        ["UpdateFound"]    = "A new version (v{0}) is available. Click the button to download it, replace this one and restart Groupa.",
        ["UpdateButtonTip"] = "A new version is available.\nClick to download it, replace this one and restart Groupa.",
        ["UpdateTitle"]    = "Groupa Update",
        ["UpdateHeading"]  = "Updating to Groupa v{0}",
        ["UpdateDownloading"] = "Downloading the new version…",
        ["UpdateCancelling"] = "Cancelling…",
        ["UpdateRestarting"] = "Updated. Restarting Groupa…",
        ["UpdateErrDownload"] = "The new version could not be downloaded. Check your internet connection.",
        ["UpdateErrVerify"] = "The downloaded file is not valid, so it was not installed.",
        ["UpdateErrWrite"] = "The files in Groupa's folder cannot be replaced.",
        ["UpdateErrOther"] = "The update could not be installed.",
        ["UpdateManualHint"] = "You can keep using the current version.",
        ["UpdateOpenReleasePage"] = "Open release page",
    };

    private static Dictionary<string, string>? _current;
    private static string? _forcedLang;

    /// <summary>
    /// Set forced language from preferences. Call before any Get().
    /// </summary>
    public static void SetLanguage(string lang)
    {
        _forcedLang = lang;
        _current = null; // reset cache
    }

    /// <summary>The texts for a language preference: "ko", "en", or (anything else) the language of Windows.</summary>
    private static Dictionary<string, string> Table(string? language)
    {
        string lang = !string.IsNullOrEmpty(language) && language != "system"
            ? language
            : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return lang == "ko" ? Ko : En;
    }

    private static Dictionary<string, string> Current => _current ??= Table(_forcedLang);

    public static string Get(string key)
    {
        return Current.TryGetValue(key, out var value) ? value : key;
    }

    /// <summary>
    /// A text in the language of a language preference, whatever language Groupa itself is using.
    /// (Preferences shows the language being picked there before it is saved.)
    /// </summary>
    public static string Get(string key, string? language)
    {
        return Table(language).TryGetValue(key, out var value) ? value : key;
    }

    public static bool IsKorean => Current == Ko;

    /// <summary>English was picked in Preferences, as opposed to following the language of Windows.</summary>
    public static bool EnglishChosen => _forcedLang == "en";
}
