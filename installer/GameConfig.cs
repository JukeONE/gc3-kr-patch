// =====================================================================
//  게임별 설정 — 갤럭틱 시빌라이제이션 3 한글패치
// =====================================================================
static class GameConfig
{
    // 창 제목(작업 표시줄)과 화면 위 큰 제목
    public const string WindowTitle = "갤럭틱 시빌라이제이션 3 한글패치";
    public const string ScreenTitle = "GALACTIC CIVILIZATIONS III";

    // 화면 제목 아래 작은 글씨
    public const string SubTitle = "한글패치 v" + Version;

    // 설치기 안내 문구에 쓰는 패치 이름 (받침 없는 말로 끝나게)
    public const string PatchName = "한글패치";

    // 패치 버전. 올리면 이미 설치한 사람에게 "업데이트 있음"으로 표시됨
    public const string Version = "1.04";

    // 스팀 앱 번호 (참고용 — 실행 버튼은 2026-11-25에 없앰)
    public const string SteamAppId = "226860";

    // 스팀 라이브러리 안 폴더 이름 (steamapps\common\여기)
    public const string SteamFolder = "Galactic Civilizations III";

    // GOG 게임 번호 (레지스트리에서 설치 폴더 찾기)
    public const string GogGameId = "1444400383";

    // 게임 폴더인지 확인할 파일 (게임 폴더 기준 상대 경로)
    public const string CheckFile = "GalCiv3.exe";

    // 게임 실행 중인지 확인할 프로세스 이름 (.exe 빼고)
    public const string ProcessName = "GalCiv3";

    // 게임 폴더에 남길 설치 기록 파일 이름
    public const string RecordFile = "kimjuke_patch.txt";

    // true면 patch/ 파일 중 게임에 그 폴더가 있을 때만 복사 (없는 DLC 폴더는 만들지 않음)
    public const bool CopyOnlyIntoExistingFolders = true;
}
