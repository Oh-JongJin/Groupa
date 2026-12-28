<p align="center">
  <img src="docs/assets/icon-240.png" alt="" width="96" />
</p>

<h1 align="center">Groupa</h1>

<p align="center">
  <b>작업 표시줄에는 아이콘 하나만.</b><br />
  자주 쓰는 앱·파일·폴더·웹 주소를 넣어 두고, 숫자 키나 이름으로 바로 실행하는 런처입니다.
</p>

<p align="center">
  <a href="https://oh-jongjin.github.io/Groupa/"><b>웹사이트</b></a> ·
  <a href="https://github.com/Oh-JongJin/Groupa/releases/latest"><b>내려받기</b></a> ·
  <a href="#설치">설치</a> ·
  <a href="#키보드">키보드</a> ·
  <a href="README.md">English</a>
</p>

<p align="center">
  <a href="https://github.com/Oh-JongJin/Groupa/releases/latest"><img src="https://img.shields.io/github/v/release/Oh-JongJin/Groupa?label=%EC%B5%9C%EC%8B%A0%20%EB%B2%84%EC%A0%84&amp;color=1667d9" alt="최신 버전" /></a>
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/macOS-13%2B-000000?logo=apple" alt="macOS 13+" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Oh-JongJin/Groupa" alt="MIT 라이선스" /></a>
  <a href="https://blog.naver.com/PostList.naver?blogId=oricori&amp;from=postList&amp;categoryNo=4"><img src="https://img.shields.io/badge/블로그-03C75A?logo=naver&amp;logoColor=white" alt="블로그" /></a>
</p>

<p align="center">
  <a href="https://oh-jongjin.github.io/Groupa/"><img src="docs/howtouse_kor.gif" alt="작업 표시줄의 Groupa 아이콘을 누르면 앱 목록이 아이콘 위에 뜨고, 앱을 누르면 열립니다. 이어서 단축키로 열어 숫자 키로 실행하고, 방향키로 그룹을 넘기고, 이름을 입력해 찾아 Enter로 실행합니다." width="860" /></a><br />
  <sub>그림으로 보여 주는 예시입니다. <a href="https://oh-jongjin.github.io/Groupa/">웹사이트</a>에서는 직접 눌러 볼 수 있습니다.</sub>
</p>

## 기능

- **아이콘 하나에서 바로 실행**: 작업 표시줄(macOS는 메뉴 막대)의 아이콘을 누르면 목록이 뜹니다. 목록 오른쪽의 숫자가 실행 키입니다.
- **입력해서 찾기**: 팝업이 열린 채로 입력하면 모든 그룹에서 이름으로 찾습니다. 한글은 조합하는 중에도 찾습니다.
- **그룹**: 업무용, 개발용처럼 나눠 등록합니다. 그룹은 탭으로 나타나고 `←` `→`로 넘깁니다.
- **앱·파일·폴더·웹 주소**: 실행 파일뿐 아니라 문서, 폴더, 웹 주소도 등록합니다. Windows에서는 창에 끌어다 놓아도 됩니다.
- **글로벌 단축키**: 원하는 키 조합을 정해 두면 어떤 프로그램을 쓰고 있든 팝업을 엽니다.
- **다크·라이트, 한국어·영어**: 환경 설정에서 고르거나 시스템 설정을 따르게 둡니다.
- **수집하는 정보 없음**: 설정과 앱 목록은 내 컴퓨터에만 저장됩니다. 네트워크는 업데이트 확인과 내려받기에만, GitHub로만 연결하고 끌 수 있습니다.

## 스크린샷

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot_dark_kor.png" />
    <img src="docs/screenshot_light_kor.png" alt="Windows의 Groupa 팝업. 왼쪽은 그룹 탭과 앱마다 붙은 숫자 키, 키보드로 고른 줄이 보이는 모습이고, 오른쪽은 모든 그룹에서 이름으로 찾는 모습입니다." width="760" />
  </picture>
</p>
<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot_settings_dark_kor.png" />
    <img src="docs/screenshot_settings_light_kor.png" alt="그룹의 앱 목록을 보여 주는 그룹 설정 창과, 테마·언어·단축키·업데이트를 정하는 환경 설정 창." width="760" />
  </picture><br />
  <sub>Windows 앱의 모습입니다. 목록은 예시입니다.</sub>
</p>

## 설치

설치 프로그램이 없습니다. [최신 릴리스](https://github.com/Oh-JongJin/Groupa/releases/latest)에서 받아 압축을 풀고 실행하면 됩니다.

**Windows 10 / 11**

1. `Groupa_vX.Y.Z_Windows.zip`을 받아 원하는 폴더에 압축을 풉니다.
2. `Groupa.exe`를 작업 표시줄로 끌어다 고정합니다.
3. 작업 표시줄의 아이콘을 누르면 됩니다.

**macOS 13 이상**

1. `Groupa_vX.Y.Z_macOS.zip`을 받아 압축을 풉니다.
2. `Groupa.app`을 열고, 응용 프로그램 폴더에 설치할지 물으면 **설치**를 누릅니다.
3. 메뉴 막대의 Groupa 아이콘을 누르면 됩니다.

**처음 실행할 때**

- Groupa는 코드 서명이 되어 있지 않아 경고가 뜰 수 있습니다.
  - Windows: "Windows의 PC 보호" 창에서 **추가 정보 → 실행**
  - macOS: **시스템 설정 → 개인정보 보호 및 보안 → 그래도 열기**
- Windows용은 [.NET 8 데스크톱 런타임](https://dotnet.microsoft.com/download/dotnet/8.0)이 필요합니다. PC에 없으면 설치 안내가 뜹니다.
- 릴리스 파일은 이 저장소의 소스로 GitHub Actions([release.yml](.github/workflows/release.yml))에서만 빌드합니다.

## 키보드

팝업이 열려 있을 때 쓰는 키입니다.

| 키 | 동작 |
| --- | --- |
| `1` ~ `9` | 앞에서부터 1~9번째 앱 실행 |
| `↑` `↓` / `Enter` | 이동 / 실행 |
| `←` `→` | 그룹 전환 |
| `Ctrl+Z` | 방금 지운 항목 되살리기 |
| 글자 입력 | 모든 그룹에서 이름으로 찾기. `Enter`로 맨 위 결과 실행 |
| `Esc` | 검색 지우기, 팝업 닫기 |

앱을 추가하거나 정리하려면 팝업 아래의 **그룹 설정**을, 단축키·테마·언어를 바꾸려면 **환경 설정**을 누릅니다.

## 더 알아보기

자주 묻는 질문은 [웹사이트](https://oh-jongjin.github.io/Groupa/#faq)에 있습니다.

<details>
<summary><b>업데이트</b></summary>

새 버전이 나오면 팝업 아래에 업데이트 버튼이 나타납니다. 환경 설정의 **업데이트 확인**으로 바로 확인할 수도 있습니다.

- **Windows**: 버튼을 누르면 내려받아 교체하고 다시 시작합니다. 설정과 작업 표시줄 고정은 그대로입니다.
- **macOS**: 버튼을 누르면 릴리스 페이지가 열립니다. 받은 `Groupa.app`을 열면 쓰던 Groupa를 새 버전으로 바꿀지 묻습니다.
</details>

<details>
<summary><b>제거</b></summary>

1. 환경 설정에서 **Windows 시작 시 실행**을 끄고(macOS는 **로그인 시 열기**), Groupa를 종료합니다.
2. `Groupa.exe`(macOS는 `Groupa.app`)를 지웁니다.
3. 설정까지 지우려면 `%LOCALAPPDATA%\Groupa`(macOS는 `~/Library/Application Support/Groupa`) 폴더를 지웁니다.
</details>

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
