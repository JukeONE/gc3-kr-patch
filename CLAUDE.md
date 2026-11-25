# 김쥬크 설치기 — 작업 규칙 (Claude가 먼저 읽을 것)

사용자(김쥬크)의 한글패치용 주크박스 설치기 기본틀. 답변과 안내는 모두 한국어로.

## 가장 먼저
- **패치 프로그램은 늘 이 김쥬크 설치기 틀로 만든다** (bat/PowerShell 패치로 따로 만들지 않음. 2026-11-17 사용자 지시)
- **배경음은 고정: FTL 한글패치 설치기 곡** ("Psychedelic Blues Rock Instrumental" by nickpanek, Pixabay)을 **모노 48kbps(32kHz, CBR, 약 0.98MB)**로 줄인 `music/bgm.mp3`. `bgm.env`·`bgm.beat`와 한 세트(곡 길이 2:43 그대로라 박자 자료도 그대로). 곡·음질을 바꾸지 말 것 — 설치기 크기 때문 (2026-11-17 사용자 지시)
- **게임 제목은 스피커 단추에 닿으면 글자를 줄여서** 한 줄에 다 들어가게 한다 (26px → 최소 12px, 작아지면 번짐 얇게·속 색 밝게). `MainForm.cs` DrawScreen/Glow에 들어 있음 — 지우지 말 것
- 이 틀과 작업일지의 집: 사용자 PC `D:\kjins` (`설치기_기본틀\`, `작업일지\`). 작업하면 `작업일지\`에 날짜별로 기록

## 빌드 — 반드시 지킬 것
- 빌드는 **`NAME=게임이름_KR_v1.0 sh tools/build.sh`** 한 가지로만 한다. mcs를 직접 부르지 말 것.
- 빌드 스크립트가 하는 일:
  1. .NET Framework 4.8 **참조 어셈블리**(`/usr/lib/mono/4.8-api`)를 찾아서 그것만으로 컴파일 (`-nostdlib`)
  2. 빌드 후 `tools/check.cs`로 Windows .NET Framework 4.8에 없는 API를 쓰는지 검사
  3. 검사에 걸리면 exe를 지우고 실패로 끝남
- 참조 어셈블리가 없다고 멈추면 설치부터: 우분투 `sudo apt-get install -y mono-devel` (mono-mcs만으로는 부족), conda는 `conda install -c conda-forge mono`
- 끝에 **"API 검사 통과"**가 찍힌 exe만 사용자에게 보낸다.

### 왜 이렇게 하나 (실제로 겪은 오류)
- 2026-11 다크 메시아 설치기: 우분투 apt의 mono(참조 어셈블리 없음)로 빌드했더니 `"...".Split(' ')`가
  mono 전용 `string.Split(char, StringSplitOptions)`에 연결됨 → **Windows에서 실행해도 창도 오류도 없이 바로 꺼짐.**
- 증상이 "실행했는데 무반응"이면 가장 먼저 이 검사를 돌려 볼 것:
  `mono build/check/check.exe build/이름.exe /usr/lib/mono/4.8-api`
- 코드에서도 오버로드가 갈리는 호출은 피한다. 예: `Split(' ')` 대신 `Split(new[] { ' ' })`

## 리눅스에서 미리 띄워 보기 (선택)
- `apt-get install -y xvfb libgdiplus` 후 `Xvfb :99 &` → `DISPLAY=:99 mono build/이름.exe`
- 창 그리기는 Windows 전용 user32 함수라 `GetDC` EntryPointNotFound가 나면 정상(그 전 단계까지 통과했다는 뜻).

## 공개 배포용은 kjpatch.txt 방식으로
- 깃허브 등 공개 배포에는 게임 원본/수정 파일을 넣을 수 없음 → `patch/kjpatch.txt` 명령으로 고친다
  - `BYTES`(원본 MD5 확인 후 바이트 수정), `REPLACE`(원본이 맞을 때만 통째 교체, 새 파일은 `patch/kjdata/`),
    `KVADD`(Source 엔진 UTF-16 문구 파일에 없는 줄 추가), `LEGACY`(예전 bat 패치 백업 폴더 되돌리기)
  - 형식은 `installer/Patcher.cs` 맨 위 설명. 예: 다크 메시아(`D:\kjins\다크메시아\patch\kjpatch.txt`)
- 직접 만든 파일(글꼴, 번역 텍스트 등)은 `patch/` 아래 게임 폴더와 같은 경로에 두면 그대로 복사됨

## 저장소 구조와 규칙
- 게임별로 고칠 곳은 `installer/GameConfig.cs`와 `patch/` 폴더뿐. 게임별 작업은 브랜치(예: `dark-messiah`)로 하고 `main`은 기본틀로 유지.
- 공개 저장소에는 게임 원본 파일을 올리지 않는다.
- 화면 안에 제작자 표기는 넣지 않는다 (간판에 KIM JUKE / 김쥬크가 있음). 배포 zip 이름에도 닉네임은 넣지 않아도 됨.
- 배경음은 저작권 없는 곡만. 배포 읽어주세요.txt에 곡 출처를 적는다 (`music/CREDITS.txt`)
