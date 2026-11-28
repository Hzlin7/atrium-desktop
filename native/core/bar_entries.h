// The bar's own entries (the logo, Launchpad, the tray, the status, the clock, ...): their keys, shared by
// bar.cpp and bar_entries.cpp.
#pragma once

#include <string>

namespace atrium {

inline constexpr wchar_t kClockKey[] = L"#clock", kStartKey[] = L"#start", kNotifyKey[] = L"#notify", kTrayKey[] = L"#tray", kImeKey[] = L"#ime",
                         kStatusKey[] = L"#status", kMoreKey[] = L"#more", kDesktopKey[] = L"#desktop", kLaunchpadKey[] = L"#launchpad",
                         kMusicKey[] = L"#music", kStacksKey[] = L"#stacks";

// Bar entries and the clock start with '#'; app keys are AUMIDs or paths.
inline bool IsEntry(const std::wstring& key) { return !key.empty() && key[0] == L'#'; }

// The bar's own entries an icon pack may draw (docs/ICON-PACKS.md): the logo, Launchpad, the tray,
// notifications and the folder stack. The status ring, the input method letter, the now-playing bars
// and the Show Desktop slot are drawn live and keep their own mark.
inline bool IsIconPackEntry(const std::wstring& key)
{
    return key == kStartKey || key == kLaunchpadKey || key == kTrayKey || key == kNotifyKey || key == kStacksKey;
}

} // namespace atrium
