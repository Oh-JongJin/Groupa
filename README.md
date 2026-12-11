# Groupa

<p align="center">
  <b>한국어</b> | <a href="README_eng.md">English</a>
</p>

<p align="center">
  <img src="docs/groupa_icon.png" alt="Groupa Icon" width="128" />
</p>

<p align="center">
  <b>Windows 작업 표시줄 퀵 런처</b>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-blue?logo=dotnet" alt=".NET 8" />
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="License" />
</p>

---

작업 표시줄에 고정해두고, 클릭하면 자주 쓰는 앱 목록이 점프 리스트처럼 팝업으로 뜹니다.

## Demo
![Groupa Demo](docs/howtouse.gif)

## Features
- 작업 표시줄 아이콘 바로 위에 팝업이 표시됨 (멀티 모니터, 가운데 정렬 작업 표시줄 지원)
- 여러 그룹으로 앱을 나누어 관리
- 앱, 파일, 폴더, URL 등록 가능
- 다크/라이트 테마 — Windows 설정을 실행 중에도 따라가며, 고대비 모드 지원
- OS 표시 언어에 따라 한국어/영어 자동 전환
- 테마와 언어는 환경 설정에서 직접 지정할 수 있고 저장 즉시 적용
- 글로벌 단축키로 팝업 열기 (백그라운드 실행)
- Windows 시작 시 자동 실행 (백그라운드 실행 중일 때, 팝업 없이 트레이에서 시작)
- 백그라운드 실행 중에 예기치 못한 오류로 꺼지면 자동으로 다시 시작하고 알림으로 알려 줌 (오류 기록은 `error.log`)
- 새 버전이 나오면 팝업에 업데이트 버튼 표시 — 누르면 내려받아 교체하고 다시 시작 (아래 [업데이트](#업데이트) 참고)
- 단일 exe, 별도 설치 불필요

### 팝업
- 키보드만으로 탐색하고 실행 가능 (아래 단축키 참고)
- 항목의 ✕ 버튼으로 빠른 삭제 — 6초 동안 실행 취소 가능
- 빈 그룹에서는 안내와 함께 앱 추가 버튼 표시
- `Esc`, 팝업 바깥 클릭, 작업 표시줄 아이콘 재클릭으로 닫기

### 그룹 설정
- 탐색기에서 파일을 끌어다 놓아 추가, 항목을 끌어서 순서 변경
- [추가 ▾] 메뉴에서 앱 또는 파일 / 폴더 / URL 추가
- 항목 우클릭 메뉴, 이름 변경 (비워두면 자동 이름으로 복원)
- 계산기, 메모장 같은 Windows 기본 앱은 시작 메뉴에 표시되는 이름으로 자동 표시

## Keyboard Shortcuts
**팝업**

| 키 | 동작 |
| --- | --- |
| `↑` / `↓` | 항목 이동 |
| `Enter` | 선택한 항목 실행 |
| `1` ~ `9` | 해당 순서의 항목 바로 실행 |
| `←` / `→`, `Ctrl+Tab` / `Ctrl+Shift+Tab` | 그룹 전환 |
| `Ctrl+Z` | 빠른 삭제 실행 취소 |
| `Esc` | 팝업 닫기 |

**그룹 설정**

| 키 | 동작 |
| --- | --- |
| `F2` | 이름 변경 |
| `Del` | 항목 삭제 |
| `Alt+↑` / `Alt+↓` | 순서 변경 |

## Installation
**요구 사항**
- Windows 10 ~ (64비트)

**사용 방법**
1. [Releases](https://github.com/Oh-JongJin/Groupa/releases) 페이지에서 최신 버전의 `Groupa_vX.Y.Z_Windows.zip` 다운로드
2. 원하는 폴더에 압축 해제
3. `Groupa.exe` 파일을 작업 표시줄로 이동
4. 작업 표시줄에서 클릭하여 사용

> `Groupa.exe`는 코드 서명이 되어 있지 않아, 처음 실행할 때 **Windows의 PC 보호** 창이 뜰 수 있습니다. **추가 정보 → 실행**을 누르면 실행되고, 다음부터는 뜨지 않습니다. 자세한 내용은 아래 [코드 서명](#코드-서명)을 참고하세요.

**제거 방법**

Groupa는 설치 프로그램 없이 exe 하나로 동작하므로, 아래 순서로 지우면 흔적이 남지 않습니다.
1. 환경 설정에서 `Windows 시작 시 실행`을 켜 두었다면 먼저 끄고 저장 (시작 프로그램 항목이 지워집니다)
2. 백그라운드에서 실행 중이면 트레이 아이콘 우클릭 → **닫기**로 종료하고, 작업 표시줄 고정을 해제
3. `Groupa.exe` 삭제
4. 설정과 캐시까지 지우려면 `%LOCALAPPDATA%\Groupa` 폴더 삭제

## 업데이트
- Groupa는 하루에 한 번 정도 GitHub의 최신 릴리스를 확인합니다. 환경 설정의 **업데이트 자동 확인**으로 끌 수 있습니다.
- 바로 확인하려면 환경 설정의 **업데이트 확인** 버튼을 누릅니다. 새 버전이 있으면 그 버튼이 **vX.Y.Z 업데이트**로 바뀌고, 누르면 업데이트합니다.
- 새 버전이 있으면 팝업 아래쪽에 **vX.Y.Z 업데이트** 버튼이 나타납니다. 누르기 전에는 아무것도 내려받거나 설치하지 않습니다.
- 버튼을 누르면 `Groupa_vX.Y.Z_Windows.zip`을 내려받아 크기와 SHA-256을 확인한 뒤 `Groupa.exe`를 교체하고 다시 시작합니다. 경로가 그대로라 작업 표시줄 고정과 설정은 유지됩니다.
- 이전 exe는 `Groupa.old.exe`로 이름이 바뀌었다가 다음 실행 때 자동으로 삭제됩니다.
- 실패하면(오프라인, 폴더 쓰기 권한 없음 등) 지금 버전을 그대로 두고 릴리스 페이지를 여는 버튼을 보여 줍니다.
- macOS는 확인 방법(자동 확인, **업데이트 확인** 버튼)은 같지만 직접 교체하지 않습니다. 버튼이 **새 버전 vX.Y.Z 내려받기**로 바뀌고, 누르면 릴리스 페이지가 열립니다 (아래 [macOS](#macos) 참고).

## Build from Source
```bash
git clone https://github.com/Oh-JongJin/Groupa.git
cd Groupa
dotnet publish -c Release -r win-x64
```

출력 경로: `bin/Release/net8.0-windows/win-x64/publish/Groupa.exe`

## macOS
v1.4.0부터 macOS용도 함께 배포합니다. 메뉴 막대 아이콘을 클릭하면 같은 팝업이 뜹니다.

**요구 사항**
- macOS 13 이상 (Apple Silicon / Intel)

**사용 방법**
1. [Releases](https://github.com/Oh-JongJin/Groupa/releases) 페이지에서 `Groupa_vX.Y.Z_macOS.zip` 다운로드
2. 압축을 풀고 `Groupa.app`을 응용 프로그램 폴더로 이동
3. 처음 열 때 "확인되지 않은 개발자" 경고가 뜨면 **시스템 설정 → 개인정보 보호 및 보안 → 그래도 열기**
4. 메뉴 막대의 Groupa 아이콘을 클릭하여 사용 (우클릭: 그룹 설정 / 환경 설정 / 종료)

**Windows 버전과 다른 점**
- 팝업이 작업 표시줄 대신 메뉴 막대 아이콘 아래에 표시됩니다
- 그룹 설정에서 파일을 끌어다 놓아 추가하는 기능은 없습니다 ([추가 ▾] 메뉴 사용)
- 순서 변경 단축키는 `Option+↑` / `Option+↓`, 실행 취소는 `Cmd+Z`도 가능합니다
- 설정 파일은 `~/Library/Application Support/Groupa`에 같은 형식으로 저장됩니다
- 항상 메뉴 막대에 상주하므로 `background_enabled`, `start_with_windows` 설정은 사용하지 않습니다 (글로벌 단축키는 그대로 사용 가능)
- 로그인할 때 자동으로 열려면 환경 설정의 **로그인 시 열기**를 켭니다. macOS 로그인 항목에 등록되며 `preferences.json`에는 저장하지 않습니다
- 다른 앱과 단축키가 겹쳐도 등록은 실패하지 않습니다. 단축키로 쓸 수 없는 조합(예: Windows에서 설정한 `Tab`)이면 팝업 아래쪽과 메뉴 막대 아이콘 툴팁에 표시됩니다
- 새 버전이 있으면 팝업 아래쪽과 환경 설정의 **업데이트 확인** 버튼이 **새 버전 vX.Y.Z 내려받기**로 바뀌고, 누르면 릴리스 페이지가 열립니다. 앱을 직접 교체하지는 않으므로 내려받은 `Groupa.app`으로 응용 프로그램 폴더의 앱을 바꿔 주세요 (설정은 그대로 유지됨)

**소스에서 빌드** (Xcode 필요)
```bash
cd macos
./build.sh
```

출력 경로: `macos/build/Groupa.app`

## Configuration
설정 파일은 `%LOCALAPPDATA%\Groupa` 폴더에 저장됩니다 (첫 실행 시 자동 생성). 보통은 그룹 설정과 환경 설정 창에서 편집하면 됩니다.

**`config.json`** — 그룹과 앱 목록

```json
{
  "groups": [
    {
      "group_name": "Groupa",
      "apps": [
        { "name": "", "path": "C:\\Windows\\System32\\notepad.exe" },
        { "name": "", "path": "calc.exe" },
        { "name": "", "path": "https://github.com" }
      ]
    }
  ]
}
```

- `name` — 비워두면 OS 언어에 맞게 자동 감지, 직접 입력하면 커스텀 이름 사용
- `path` — 전체 경로, 파일명 (PATH 자동 검색), 폴더 또는 URL
- 이전 버전의 단일 그룹 형식(`group_name` + `apps`)은 자동으로 변환됩니다

**`preferences.json`** — 환경 설정

| 키 | 값 | 기본값 |
| --- | --- | --- |
| `theme` | `system` / `dark` / `light` | `system` |
| `language` | `system` / `ko` / `en` | `system` |
| `background_enabled` | 트레이에 상주하는 백그라운드 실행 (팝업이 더 빨리 열림) | `false` |
| `start_with_windows` | Windows 시작 시 팝업 없이 실행 (백그라운드 실행이 켜져 있을 때만). 환경 설정 창에서 바꿔야 시작 프로그램에 등록/해제됨 | `false` |
| `hotkey_enabled` | 글로벌 단축키 (켜면 백그라운드 실행도 항상 켜짐) | `false` |
| `hotkey_modifiers`, `hotkey_key` | 단축키 조합. 키 이름은 `G`, `F1`, `D1`(숫자 1), `Space` 등 | `Ctrl+Shift` + `G` |
| `popup_position` | 단축키로 열 때의 팝업 위치: `taskbar`(작업 표시줄 아이콘 위) / `cursor`(마우스 커서 위치) | `taskbar` |
| `update_check_enabled` | 하루에 한 번 정도 새 릴리스를 확인하고 팝업에 업데이트 버튼 표시 | `true` |

> 작업 표시줄이나 트레이 아이콘을 클릭해 열 때는 `popup_position`과 관계없이 항상 아이콘 위에 표시됩니다.
>
> 단축키를 다른 프로그램이 이미 쓰고 있으면 등록할 수 없습니다. 환경 설정 창이 저장 전에 알려 주고, 실행 중에 등록하지 못하면 알림과 트레이 아이콘 툴팁으로 알려 줍니다.
>
> 예기치 못한 오류는 같은 폴더의 `error.log`에 기록됩니다 (약 512KB가 넘으면 `error.old.log`로 바뀜). 같은 오류로 계속 꺼지는 것을 막기 위해, 실행한 지 1분이 안 돼 꺼지거나 자동으로 다시 시작한 뒤 10분 안에 또 꺼지면 다시 시작하지 않습니다. 문제를 알릴 때 이 파일을 첨부해 주시면 도움이 됩니다. 파일 경로에 Windows 사용자 이름(`C:\Users\이름\...`)이 들어 있을 수 있으니, 공개된 이슈에 올리기 전에 확인하고 필요하면 지워 주세요.
>
> `Windows 시작 시 실행`을 켠 채로 Groupa.exe를 지우려면, 먼저 환경 설정에서 이 옵션을 꺼 주세요 (시작 프로그램 항목이 함께 지워집니다).

## Tech Stack
- .NET 8.0 / WPF
- Windows 11 Fluent Design (Mica 배경, 둥근 모서리)
- Shell32 `SHGetFileInfoW` 아이콘 추출
- UI Automation API 작업 표시줄 감지
- DWM `DwmSetWindowAttribute` 테마 전환

## 코드 서명
Windows용 `Groupa.exe`와 macOS용 `Groupa.app`은 코드 서명이 되어 있지 않습니다. 그래서 처음 실행할 때 Windows에서는 SmartScreen 경고가, macOS에서는 "확인되지 않은 개발자" 경고가 뜰 수 있습니다.

- 릴리스 파일은 이 저장소의 소스에서 GitHub Actions([release.yml](.github/workflows/release.yml))로만 빌드합니다. 사람이 따로 빌드한 파일은 올리지 않습니다.
- 직접 확인하고 싶다면 [Build from Source](#build-from-source)대로 소스에서 빌드해 쓸 수 있습니다.
- 개인정보 처리: 아래 [Privacy policy](#privacy-policy)

## Privacy policy
Groupa는 사용자 정보를 수집하지 않으며, 등록한 앱 목록이나 설정을 어디에도 보내지 않습니다. Groupa가 스스로 네트워크에 연결하는 경우는 아래 두 가지뿐이고, 둘 다 GitHub로만 연결합니다.

- **업데이트 확인**: 하루에 한 번 정도 `api.github.com`에서 이 저장소의 최신 릴리스 정보를 읽습니다. 요청에는 앱 이름과 버전(예: `Groupa/1.5.0`)만 들어갑니다. 환경 설정의 **업데이트 자동 확인**을 끄면 연결하지 않습니다.
- **업데이트 내려받기**: 팝업의 업데이트 버튼을 눌렀을 때만 `github.com`에서 릴리스 파일을 내려받습니다 (macOS는 브라우저로 릴리스 페이지를 엽니다).

이 연결에는 [GitHub 개인정보 처리방침](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement)이 적용됩니다 (다른 웹 요청과 마찬가지로 GitHub는 접속한 IP 주소를 알 수 있습니다). 설정과 앱 목록은 PC 안(`%LOCALAPPDATA%\Groupa`, macOS는 `~/Library/Application Support/Groupa`)에만 저장됩니다. Windows의 오류 기록(`error.log`)도 같은 폴더에만 남고 어디로도 보내지 않습니다.

## License
MIT License