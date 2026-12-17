<p align="center">
  <img src="docs/groupa_icon.png" alt="Groupa" width="112" />
</p>

<h1 align="center">Groupa</h1>

<p align="center">
  자주 쓰는 앱을 작업 표시줄 아이콘 하나에 모아 두는 런처
</p>

<p align="center">
  <b>한국어</b> | <a href="README.md">English</a> | <a href="https://oh-jongjin.github.io/Groupa/">웹사이트</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/macOS-13%2B-000000?logo=apple" alt="macOS 13+" />
  <img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="License" />
  <a href="https://blog.naver.com/PostList.naver?blogId=oricori&amp;from=postList&amp;categoryNo=4"><img src="https://img.shields.io/badge/블로그-03C75A?logo=naver&amp;logoColor=white" alt="블로그" /></a>
</p>

![Groupa](docs/howtouse.gif)

## 기능
- 작업 표시줄의 Groupa 아이콘을 누르면 앱 목록이 아이콘 바로 위에 뜹니다
- 앱·파일·폴더·웹 주소를 그룹으로 나눠 등록
- 키보드로 바로 실행 (`1`~`9`, 방향키, `Enter`)
- 글로벌 단축키, Windows 시작 시 실행
- 다크/라이트 테마, 한국어/영어
- 새 버전 알림 (Windows는 버튼 한 번으로 업데이트)
- 설치 없이 exe 하나 (Windows)

## 설치

### Windows
1. [Releases](https://github.com/Oh-JongJin/Groupa/releases/latest)에서 `Groupa_vX.Y.Z_Windows.zip`을 받아 원하는 폴더에 압축을 풉니다
2. `Groupa.exe`를 작업 표시줄로 끌어다 고정합니다
3. 작업 표시줄의 아이콘을 누르면 됩니다

### macOS (13 이상)
1. [Releases](https://github.com/Oh-JongJin/Groupa/releases/latest)에서 `Groupa_vX.Y.Z_macOS.zip`을 받아 압축을 풉니다
2. `Groupa.app`을 열고, 응용 프로그램 폴더에 설치할지 물으면 **설치**를 누릅니다 (직접 옮겨도 됩니다)
3. 메뉴 막대의 Groupa 아이콘을 누르면 됩니다

### 코드 서명
Groupa는 코드 서명이 되어 있지 않아 처음 실행할 때 경고가 뜰 수 있습니다.
- **Windows**: "Windows의 PC 보호" 창에서 **추가 정보 → 실행**
- **macOS**: **시스템 설정 → 개인정보 보호 및 보안 → 그래도 열기**

릴리스 파일은 이 저장소의 소스로 GitHub Actions([release.yml](.github/workflows/release.yml))에서만 빌드합니다.

## 사용법
- **앱 추가·정리**: 팝업 아래 **그룹 설정** (Windows는 파일을 끌어다 놓아도 됩니다)
- **단축키·테마·언어**: 팝업 아래 **환경 설정**
- **닫기**: `Esc` 또는 팝업 바깥 클릭

| 키 | 동작 |
| --- | --- |
| `1` ~ `9` | 앞에서부터 1~9번째 앱 실행 (팝업 오른쪽의 숫자) |
| `↑` `↓` / `Enter` | 이동 / 실행 |
| `←` `→` | 그룹 전환 |
| `Ctrl+Z` | 방금 지운 항목 되살리기 |
| 글자 입력 | 모든 그룹에서 이름으로 찾기. `Enter`로 맨 위 결과 실행, `Esc`로 검색 지우기 |

## 업데이트
새 버전이 나오면 팝업 아래에 업데이트 버튼이 나타납니다. 환경 설정의 **업데이트 확인**으로 바로 확인할 수도 있습니다.
- **Windows**: 버튼을 누르면 내려받아 교체하고 다시 시작합니다. 설정과 작업 표시줄 고정은 그대로입니다.
- **macOS**: 버튼을 누르면 릴리스 페이지가 열립니다. 받은 `Groupa.app`을 열면 쓰던 Groupa를 새 버전으로 바꿀지 묻습니다.

## 개인정보
Groupa는 사용자 정보를 수집하지 않습니다. 네트워크는 업데이트 확인과 내려받기에만, GitHub로만 연결합니다(환경 설정에서 끌 수 있음). 설정과 앱 목록은 내 컴퓨터에만 저장됩니다.

## 제거
1. 환경 설정에서 **Windows 시작 시 실행**을 끄고(macOS는 **로그인 시 열기**), Groupa를 종료합니다
2. `Groupa.exe`(macOS는 `Groupa.app`)를 지웁니다
3. 설정까지 지우려면 `%LOCALAPPDATA%\Groupa`(macOS는 `~/Library/Application Support/Groupa`) 폴더를 지웁니다

<details>
<summary><b>설정 파일</b></summary>

`%LOCALAPPDATA%\Groupa`(macOS는 `~/Library/Application Support/Groupa`)에 저장됩니다. 보통은 그룹 설정·환경 설정 창에서 바꾸면 됩니다.

**`config.json`**: 그룹과 앱 목록

```json
{
  "groups": [
    {
      "group_name": "Groupa",
      "apps": [
        { "name": "", "path": "C:\\Windows\\System32\\notepad.exe" },
        { "name": "", "path": "https://github.com" }
      ]
    }
  ]
}
```

- `name`: 비워 두면 자동으로 이름을 붙입니다
- `path`: 전체 경로, 파일 이름(PATH에서 찾음), 폴더 또는 URL

**`preferences.json`**: 환경 설정

| 키 | 설명 | 기본값 |
| --- | --- | --- |
| `theme` | `system` / `dark` / `light` | `system` |
| `language` | `system` / `ko` / `en` | `system` |
| `background_enabled` | 트레이에 상주 (팝업이 더 빨리 열림, Windows) | `false` |
| `start_with_windows` | Windows 시작 시 실행 (환경 설정 창에서 바꿔야 적용) | `false` |
| `hotkey_enabled` | 글로벌 단축키 | `false` |
| `hotkey_modifiers`, `hotkey_key` | 단축키 조합 (`G`, `F1`, `D1`, `Space` 등) | `Ctrl+Shift` + `G` |
| `popup_position` | 단축키로 열 때 위치: `taskbar` / `cursor` | `taskbar` |
| `update_check_enabled` | 하루 한 번 새 버전 확인 | `true` |

**`error.log`** (Windows): 예기치 못한 오류 기록. 백그라운드 실행 중 오류로 꺼지면 Groupa가 알아서 다시 시작합니다. 문제를 알릴 때 첨부해 주시면 도움이 되지만, 경로에 Windows 사용자 이름이 들어 있을 수 있으니 확인한 뒤 올려 주세요.
</details>

<details>
<summary><b>소스에서 빌드</b></summary>

```bash
# Windows (.NET 8 SDK)
dotnet publish -c Release -r win-x64

# Windows 테스트
dotnet test tests/Groupa.Tests

# macOS (Xcode)
cd macos && ./build.sh

# macOS 테스트
cd macos && swift test
```
</details>

## 라이선스
[MIT](LICENSE)
