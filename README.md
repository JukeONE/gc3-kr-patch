# Galactic Civilizations III 한글패치

**갤럭틱 시빌라이제이션 3 (Galactic Civilizations III)** 한글패치입니다.
**GOG판·스팀판** 모두 지원합니다 (GOG 최종판, 스팀 현재판에서 확인). 오리지널만 가지고 있어도 쓸 수 있습니다.

## 설치
1. **[GalCiv3_KR_v1.03.zip 받기](https://github.com/JukeONE/gc3-kr-patch/raw/main/dist/GalCiv3_KR_v1.03.zip)** — 받은 파일의 압축을 풉니다.
2. 게임을 끈 상태에서 `GalCiv3_KR_v1.03.exe`를 실행합니다. GOG·스팀 게임 폴더를 자동으로 찾습니다 (못 찾으면 **[폴더]**로 `GalCiv3.exe`가 있는 폴더를 고르세요).
3. **[설치]**를 누른 뒤 설치기를 닫고, 평소처럼 게임을 실행합니다.
   - 첫 실행은 평소보다 조금 오래 걸립니다. 지운 캐시(문구 캐시 `English\Core.bin`, 글자 캐시 `K2Font*`)를 게임이 새로 만들기 때문입니다. 두 번째 실행부터는 평소 속도입니다.

- **[복원]**을 누르면 바꾼 파일이 모두 설치 전 원본으로 돌아갑니다.
- 게임이 업데이트되거나 파일 검사(복구)를 하면 패치가 풀립니다. 그때는 **[설치]**를 다시 누르면 됩니다.
- 설치 파일에는 게임 원본 데이터가 들어 있지 않습니다.
- 서명 없는 프로그램이라 Windows 경고가 뜨면 [추가 정보] → [실행]을 누르세요.
- 필요 환경: Windows 10/11 (.NET Framework 4.x 기본 포함)

## 원리
- **실행 파일(`GalCiv3.exe`)**: 글꼴에서 읽어 들이는 글자 범위에 한글(가~힣, U+AC00~D7A3)을 넣고, 글자를 그려 두는 글자판(아틀라스)을 2048에서 8192로 키웁니다.
  - 고정 위치가 아니라 **바이트 패턴 9개를 찾아** 고칩니다. 빌드마다 다른 주소 자리는 `??`로 비워 두어 GOG판·스팀판에 모두 맞습니다. 패턴을 못 찾는 판에서는 고치지 않고 알려 줍니다.
- **글꼴**: Juke Sans 3종(Regular·SemiBold·Bold)을 `Fonts\`에 넣고, `data\English\Fonts\FontDefs.xml`에서 글꼴 이름만 바꿉니다.
  - Juke Sans는 Pretendard를 게임에 맞게 고친 수정본입니다. OFL의 예약 글꼴 이름 조항에 따라 이름을 바꿨습니다.
  - 게임 글자판에 맞춰 0.92배로 줄이고 기준선을 내렸으며, 라틴·키릴·한글 음절만 남겨 크기를 줄였습니다.
- **문구**: 영어 문구 XML(`data\English\Text`, `DLC\EXP2~4\English\Text`) 362개를 한글로 바꾼 파일로 덮어씁니다.
  - 게임에 **이미 있는 폴더에만** 넣습니다. 설치하지 않은 확장팩 폴더는 만들지 않습니다.
- **캐시**: 문구 캐시(`English\Core.bin`)와 `C:\ProgramData\Stardock\Galactic Civilizations III*\K2Font*`를 지워 게임이 새로 만들게 합니다 (복원 때도 지움).
- 바꾼 원본은 `파일.kjbak`으로 백업하고, 게임 폴더에 설치 기록(`kimjuke_patch.txt`)을 남깁니다.

## 번역
- 기술 설명, 사건, 외교 대사, 종족 설명, UI 등 영어 문구 전체를 새로 번역했습니다.
- 종족마다 말투를 다르게 했습니다 (예: 요르는 "고깃덩어리 존재"를 경멸하는 기계 말투).
- 게임은 모든 문자열에 FNV-1a 32비트 해시를 붙이고, 다른 문자열과 해시가 같으면 "String collision!" 오류로 멈춥니다. `gc3-tools/hashchk.py`로 한글 문장과 게임 전체 문자열을 대조해 충돌이 없게 했습니다.
- 글꼴에 없는 기호(…, 화살표, 한자 등)는 쓰지 않았습니다.
- 오역이나 칸을 넘치는 글씨를 발견하면 [Issues](../../issues)에 알려 주세요.

## 저장소 구성
- `dist/` 배포 파일 (설치기 zip)
- `patch/` 게임에 들어가는 자료 (한글 XML, 글꼴, `kjpatch.txt` 명령 파일)
- `installer/` 설치기 소스 (C# WinForms, 주크박스 창·패치 로직)
  - `kjpatch.txt` 명령: `PATTERN`(유일 바이트열 치환), `REGEX`(텍스트 찾아 바꾸기), `CACHE`(캐시 삭제), `CLEAN`(게임 밖 캐시 삭제) 등. 형식은 `installer/Patcher.cs` 맨 위 설명 참고
- `gc3-tools/` 번역 작업 스크립트와 번역문(`tr/*.json`), 용어집(`glossary.tsv`)
  - 영어 원문(게임 파일)은 들어 있지 않습니다. 다시 만들려면 게임의 영어 XML이 필요합니다.
- `skin/`, `music/`, `lib/`, `tools/` 설치기 스킨·배경음 박자 자료·빌드 도구 (배경음 곡 파일은 포함하지 않음)
- `licenses/` 글꼴 라이선스
- 빌드: 배경음 `music/bgm.mp3`를 넣고 → `NAME=GalCiv3_KR_v1.03 sh tools/build.sh`

## 감사
- 글꼴: [Pretendard](https://github.com/orioncactus/pretendard) (길형진) — SIL Open Font License 1.1, 이름을 바꾼 수정본(Juke Sans)으로 포함
- 배경음: "Psychedelic Blues Rock Instrumental" by nickpanek ([Pixabay](https://pixabay.com/)) — Pixabay Content License, 설치기 안에만 포함
- 원작: Stardock Entertainment
