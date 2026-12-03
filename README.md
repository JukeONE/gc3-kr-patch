# 갤럭틱 시빌라이제이션 3 한글패치 — by.김쥬크

**Galactic Civilizations III** 한글패치입니다. GOG판·스팀판 모두 지원하며(GOG 최종판, 스팀 현재판에서 확인), 확장팩 없이 오리지널만 있어도 쓸 수 있습니다.

## 설치
1. [Releases](../../releases)에서 `GalCiv3_KR_v1.04.zip`을 받아 압축을 풉니다.
2. 게임을 끈 상태에서 `GalCiv3_KR_v1.04.exe`를 실행합니다. GOG·스팀 게임 폴더를 자동으로 찾습니다 (못 찾으면 **[폴더]**로 `GalCiv3.exe`가 있는 폴더를 고르세요).
3. **[설치]**를 누른 뒤 설치기를 닫고, 평소처럼 게임을 실행합니다.
   - 첫 실행은 평소보다 조금 오래 걸립니다. 지운 캐시(문구 캐시 `English\Core.bin`, 글자 캐시 `K2Font*`)를 게임이 새로 만들기 때문입니다. 두 번째 실행부터는 평소 속도입니다.

- **[복원]**을 누르면 바꾼 파일이 모두 설치 전 원본으로 돌아갑니다.
- 게임이 업데이트되거나 파일 검사(복구)를 하면 패치가 풀립니다. 그때는 **[설치]**를 다시 누르면 됩니다.
- 설치 파일에는 게임 원본 데이터가 들어 있지 않습니다.
- 서명 없는 프로그램이라 Windows 경고가 뜨면 [추가 정보] → [실행]을 누르세요.

## 내용
- 기술, 사건, 외교 대사, 종족 설명, 캠페인·튜토리얼, 은하 뉴스, 메뉴 등 게임 안 문구 전체 한글화 (기본판 + Mercenaries·Crusade·Intrigue·Retribution 확장팩과 DLC)
- 종족마다 말투를 다르게 번역 (예: 요르는 "고깃덩어리 존재"를 경멸하는 기계 말투)
- 만능 번역기가 없을 때 나오는 외계어 대사는 외계어 그대로 두고, 안내 문장만 한글화
- 실행 파일(`GalCiv3.exe`)에 한글 글자 범위(가~힣)를 넣고 글자판(아틀라스)을 2048에서 8192로 키움
  - 바이트 패턴 9개를 찾아 고치며, 빌드마다 다른 주소 자리는 `??`로 비워 GOG판·스팀판에 모두 맞음
- 한글 글꼴 Juke Sans(Pretendard 수정본) 3종을 넣고 `FontDefs.xml`의 글꼴 이름만 바꿈
- 게임에 설치된 폴더에만 문구 파일을 넣어, 없는 확장팩 폴더는 만들지 않음
- 게임 폴더 안 모든 문구 캐시(`English\Core.bin`, 캠페인·확장팩마다 따로 있음)와 글자 캐시를 지워 새로 만들게 함
- 게임은 모든 문자열에 32비트 해시를 붙이고 겹치면 "String collision!" 오류로 멈춤 → 한글 문장과 게임 전체 문자열 약 14만 개를 대조해 충돌 0건 확인

## 저장소 구성
- `patch/` 게임에 들어가는 자료 (한글 문구 XML, 글꼴, `kjpatch.txt` 명령 파일)
- `installer/` 설치 프로그램 (김쥬크 설치기, C# WinForms)
  - `kjpatch.txt` 명령: `PATTERN`(유일 바이트열 치환), `REGEX`(텍스트 찾아 바꾸기), `CACHEALL`(문구 캐시 삭제), `CLEAN`(게임 밖 캐시 삭제) 등. 형식은 `installer/Patcher.cs` 맨 위 설명 참고
- `gc3-tools/` 번역 작업 스크립트, 번역문(`tr/*.json`), 추가 번역(`extra_en2ko.json`, `label_ko.json`), 용어집(`glossary.tsv`), 해시 충돌 검사기 (영어 원문은 저작권 때문에 포함하지 않음)
- `skin/`, `music/`, `lib/`, `tools/` 설치기 스킨·배경음 박자 자료·빌드 도구 (배경음 곡 파일은 포함하지 않음)
- `licenses/` 글꼴 라이선스
- 빌드: 배경음 `music/bgm.mp3`를 넣고 → `NAME=GalCiv3_KR_v1.04 sh tools/build.sh`

## 감사
- 한글 글꼴: [Pretendard](https://github.com/orioncactus/pretendard) by 길형진 — SIL Open Font License 1.1 (이름을 바꾼 수정본 Juke Sans로 포함)
- 설치기 배경음: "Psychedelic Blues Rock Instrumental" by nickpanek ([Pixabay](https://pixabay.com/)) — Pixabay Content License
- 원작: Stardock Entertainment
