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
- 글로벌 단축키로 팝업 열기 (백그라운드 실행, Beta)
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
- 항상 메뉴 막대에 상주하므로 `background_enabled` 설정은 사용하지 않습니다 (글로벌 단축키는 그대로 사용 가능)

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
| `hotkey_enabled` | 글로벌 단축키 (켜면 백그라운드 실행도 항상 켜짐) | `false` |
| `hotkey_modifiers`, `hotkey_key` | 단축키 조합 | `Ctrl+Shift` + `G` |
| `popup_position` | 단축키로 열 때의 팝업 위치: `taskbar`(작업 표시줄 아이콘 위) / `cursor`(마우스 커서 위치) | `taskbar` |

> 작업 표시줄이나 트레이 아이콘을 클릭해 열 때는 `popup_position`과 관계없이 항상 아이콘 위에 표시됩니다.

## Tech Stack
- .NET 8.0 / WPF
- Windows 11 Fluent Design (Mica 배경, 둥근 모서리)
- Shell32 `SHGetFileInfoW` 아이콘 추출
- UI Automation API 작업 표시줄 감지
- DWM `DwmSetWindowAttribute` 테마 전환

## License
MIT License