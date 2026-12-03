// =====================================================================
//  패치 방식 (exe 안에 넣은 patch.zip을 사용)
//
//  1) 파일 덮어쓰기: patch/ 폴더의 파일을 게임 폴더 같은 위치에 복사
//     GameConfig.CopyOnlyIntoExistingFolders가 true면 게임에 그 폴더가 있을 때만 복사
//     (설치 안 된 DLC 폴더는 새로 만들지 않음)
//  2) 명령 파일 patch/kjpatch.txt (있을 때만): 원본 파일 없이 고치는 방법
//       BYTES  |파일|원본MD5|결과MD5|설명|오프셋:원래>새값 ...   (16진수, 공백으로 구분)
//       REPLACE|파일|원본MD5|kjdata/파일|설명                  (원본이 맞을 때만 통째로 교체)
//       KVADD  |파일|토큰|값                                    (Source 엔진 UTF-16 문구 파일에 없는 줄만 추가)
//       LEGACY |폴더|지울파일;지울파일                          (예전 bat 패치 백업 폴더가 있으면 먼저 되돌림)
//       PATTERN|파일|설명|원래16진수|새16진수                   (파일 안에서 딱 한 곳만 있는 바이트열을 바꿈. ??는 아무 값이나(주소 등).
//                                                               같은 파일의 PATTERN은 전부 찾았을 때만 한꺼번에 적용)
//       REGEX  |파일|설명|정규식|바꿀글                         (UTF-8 텍스트 파일 찾아 바꾸기, 대소문자 무시)
//       DELETE |파일|설명                                       (백업한 뒤 지움 — 게임이 다시 만드는 캐시 등)
//       CACHE  |파일|설명                                       (게임이 다시 만드는 캐시: 백업 없이 지움, 설치·복원 때 모두 실행)
//       CACHEALL|폴더이름|파일이름|설명                          (게임 폴더 안 모든 "폴더이름\파일이름" 캐시를 찾아 지움. 예: English|Core.bin)
//       CLEAN  |기준폴더|폴더패턴|파일패턴|설명                 (게임 폴더 밖 캐시 지우기. %ProgramData% 등 사용 가능.
//                                                               설치·복원 때 모두 실행)
//     줄 맨 앞이 #이면 주석. kjpatch.txt와 kjdata/ 폴더는 게임 폴더에 복사되지 않는다.
//
//  - 원본은 "파일.kjbak"으로 백업, 새로 생기는 파일은 기록해 두었다가 복원 때 삭제
//  - 게임 폴더에 설치 기록(GameConfig.RecordFile)을 남겨 적용 여부·버전을 판단
// =====================================================================
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

static class Patcher
{
    public static string Version { get { return GameConfig.Version; } }
    public static Action<string> Log = s => { };
    const string BackupExt = ".kjbak";
    const string Manifest = "kjpatch.txt";
    const string DataDir = "kjdata/";

    // ---------------------------------------------------------------- 게임 폴더 찾기
    public static bool IsGameDir(string d)
    {
        try { return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, GameConfig.CheckFile)); } catch { return false; }
    }

    public static string FindGameDir(string hint)
    {
        var cands = new List<string>();
        if (!string.IsNullOrEmpty(hint)) cands.Add(hint);
        cands.Add(AppDomain.CurrentDomain.BaseDirectory);
        cands.Add(Directory.GetCurrentDirectory());
        foreach (var c0 in cands)
        {
            try
            {
                var c = Path.GetFullPath(c0);
                for (int i = 0; i < 4 && c != null; i++)
                {
                    if (IsGameDir(c)) return c;
                    c = Path.GetDirectoryName(c);
                }
            }
            catch { }
        }
        foreach (var d in GogDirs()) if (IsGameDir(d)) return d;
        foreach (var lib in SteamLibraries())
        {
            var d = Path.Combine(lib, "steamapps", "common", GameConfig.SteamFolder);
            if (IsGameDir(d)) return d;
        }
        return null;
    }

    // GOG 갤럭시/오프라인 설치기가 남기는 레지스트리
    static IEnumerable<string> GogDirs()
    {
        var res = new List<string>();
        if (string.IsNullOrEmpty(GameConfig.GogGameId)) return res;
        foreach (var key in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games\", @"SOFTWARE\GOG.com\Games\" })
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(key + GameConfig.GogGameId))
                    if (k != null)
                        foreach (var v in new[] { "path", "PATH", "workingDir" })
                            if (k.GetValue(v) != null) res.Add(k.GetValue(v).ToString());
            }
            catch { }
        }
        return res;
    }

    static IEnumerable<string> SteamLibraries()
    {
        var roots = new List<string>();
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                if (k != null && k.GetValue("SteamPath") != null) roots.Add(k.GetValue("SteamPath").ToString().Replace('/', '\\'));
        }
        catch { }
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                if (k != null && k.GetValue("InstallPath") != null) roots.Add(k.GetValue("InstallPath").ToString());
        }
        catch { }
        var libs = new List<string>(roots);
        foreach (var r in roots)
        {
            try
            {
                var vdf = Path.Combine(r, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\""))
                    libs.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
            }
            catch { }
        }
        return libs.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsGameRunning()
    {
        try { return System.Diagnostics.Process.GetProcessesByName(GameConfig.ProcessName).Length > 0; } catch { return false; }
    }

    // ---------------------------------------------------------------- 설치 기록
    // 1줄: 버전, 그다음 줄: "B|상대경로"(백업한 원본) 또는 "N|상대경로"(새로 생긴 파일)
    static string RecordPath(string gameDir) { return Path.Combine(gameDir, GameConfig.RecordFile); }

    static string InstalledVersion(string gameDir)
    {
        try { var p = RecordPath(gameDir); return File.Exists(p) ? File.ReadAllLines(p).FirstOrDefault() : null; } catch { return null; }
    }

    public static bool IsPatched(string gameDir) { return InstalledVersion(gameDir) != null; }
    public static bool NeedsUpdate(string gameDir) { var v = InstalledVersion(gameDir); return v != null && v.Trim() != Version; }

    static ZipArchive OpenPatch()
    {
        var st = typeof(Patcher).Assembly.GetManifestResourceStream("patch.zip");
        if (st == null) throw new Exception("패치 파일(patch.zip)이 설치기에 들어 있지 않습니다.");
        return new ZipArchive(st, ZipArchiveMode.Read);
    }

    static string Rel(string p) { return p.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar); }

    static string Md5(string path)
    {
        using (var md5 = System.Security.Cryptography.MD5.Create())
        using (var fs = File.OpenRead(path))
            return BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
    }

    static string Md5(byte[] data)
    {
        using (var md5 = System.Security.Cryptography.MD5.Create())
            return BitConverter.ToString(md5.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    static byte[] ReadEntry(ZipArchiveEntry e)
    {
        using (var s = e.Open())
        using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
    }

    static List<string[]> ReadCommands(ZipArchive zip)
    {
        var cmds = new List<string[]>();
        var man = zip.GetEntry(Manifest);
        if (man == null) return cmds;
        foreach (var raw in Encoding.UTF8.GetString(ReadEntry(man)).Split(new[] { '\n' }))
        {
            var l = raw.TrimEnd('\r').TrimStart('\uFEFF');
            if (l.Trim().Length == 0 || l.TrimStart().StartsWith("#")) continue;
            var parts = l.Split(new[] { '|' });
            for (int i = 0; i < parts.Length; i++)
                if (!(parts[0].Trim() == "REGEX" && i >= 3)) parts[i] = parts[i].Trim();   // 정규식/바꿀글은 공백 유지
            parts[0] = parts[0].Trim();
            cmds.Add(parts);
        }
        return cmds;
    }

    // 원본을 한 번만 백업하고 기록에 남김
    static void Backup(string gameDir, string rel, List<string> record)
    {
        var dst = Path.Combine(gameDir, rel);
        var line = "B|" + rel;
        if (record.Contains(line)) return;
        var bak = dst + BackupExt;
        if (!File.Exists(bak)) File.Copy(dst, bak);
        record.Add(line);
    }

    // ---------------------------------------------------------------- 설치
    public static bool Install(string gameDir)
    {
        if (IsGameRunning()) { Log("! 게임이 실행 중입니다. 게임을 끄고 다시 시도하세요."); return false; }
        if (IsPatched(gameDir))
        {
            Log("이전 패치를 먼저 되돌립니다...");
            if (!Restore(gameDir)) return false;
        }

        var record = new List<string> { Version };
        int count = 0, skipped = 0, critical = 0;
        // 설치 도중 실패해도 그때까지 한 일은 기록이 남도록 중간 저장
        Action save = () => { try { File.WriteAllLines(RecordPath(gameDir), record); } catch { } };
        try
        {
            using (var zip = OpenPatch())
            {
                var cmds = ReadCommands(zip);

                // 예전 bat 패치 백업 폴더가 있으면 먼저 원래대로
                foreach (var c in cmds.Where(c => c[0] == "LEGACY")) Legacy(gameDir, c);

                // 1) 명령 파일 중 exe 패치(PATTERN)를 먼저: 실패하면 한글이 안 보이므로 알림
                foreach (var g in cmds.Where(c => c[0] == "PATTERN").GroupBy(c => c[1], StringComparer.OrdinalIgnoreCase))
                {
                    bool? r;
                    try { r = DoPatterns(gameDir, g.Key, g.ToList(), record); }
                    catch (Exception ex) { Log("! " + g.Key + ": " + ex.Message); r = false; }
                    if (r == true) count++;
                    else if (r == false) { skipped++; critical++; }
                    save();
                }

                // 2) 그냥 복사하는 파일
                var files = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name) && e.FullName != Manifest && !e.FullName.StartsWith(DataDir)).ToList();
                int copied = 0, noDir = 0;
                foreach (var e in files)
                {
                    var rel = Rel(e.FullName);
                    var dst = Path.Combine(gameDir, rel);
                    var dir = Path.GetDirectoryName(dst);
                    if (!Directory.Exists(dir))
                    {
                        if (GameConfig.CopyOnlyIntoExistingFolders) { noDir++; continue; }
                        Directory.CreateDirectory(dir);
                    }
                    if (File.Exists(dst)) Backup(gameDir, rel, record);
                    else record.Add("N|" + rel);
                    using (var src = e.Open())
                    using (var fs = File.Create(dst)) src.CopyTo(fs);
                    copied++;
                }
                count += copied;
                save();
                if (copied > 0) Log("파일 " + copied + "개 복사");
                if (noDir > 0) Log("게임에 없는 폴더(설치 안 된 확장팩)의 파일 " + noDir + "개는 건너뜀");

                // 3) 나머지 명령
                foreach (var g in cmds.Where(c => c[0] == "REGEX").GroupBy(c => c[1], StringComparer.OrdinalIgnoreCase))
                {
                    bool? r;
                    try { r = DoRegex(gameDir, g.Key, g.ToList(), record); }
                    catch (Exception ex) { Log("! " + g.Key + ": " + ex.Message); r = false; }
                    if (r == true) count++; else if (r == false) skipped++;
                }
                foreach (var c in cmds)
                {
                    bool? r = null;
                    try
                    {
                        if (c[0] == "BYTES") r = DoBytes(gameDir, c, record);
                        else if (c[0] == "REPLACE") r = DoReplace(gameDir, c, zip, record);
                        else if (c[0] == "KVADD") r = DoKvAdd(gameDir, c, record);
                        else if (c[0] == "DELETE") r = DoDelete(gameDir, c, record);
                    }
                    catch (Exception ex) { Log("! " + c[1] + ": " + ex.Message); r = false; }
                    if (r == true) count++;
                    else if (r == false) skipped++;
                }
                FlushKv(gameDir, record, ref count);
                save();
                foreach (var c in cmds.Where(c => c[0] == "CACHE")) DoCache(gameDir, c);
                foreach (var c in cmds.Where(c => c[0] == "CACHEALL")) DoCacheAll(gameDir, c);
                foreach (var c in cmds.Where(c => c[0] == "CLEAN")) DoClean(c);
            }
        }
        finally { save(); }
        Log(count + "건 적용, 원본은 " + BackupExt + "로 백업");
        if (critical > 0) Log("! 게임 실행 파일을 고치지 못해 한글이 깨져 보일 수 있습니다.");
        if (skipped > 0) Log("! " + skipped + "건은 게임 파일 버전이 달라 건너뛰었습니다.");
        return critical == 0;
    }

    // ---------------------------------------------------------------- PATTERN
    // mask[i]가 true인 자리는 아무 값이나 허용 (패턴의 ??: 빌드마다 다른 주소 값)
    static int Find(byte[] hay, byte[] pat, bool[] mask, int start)
    {
        if (pat.Length == 0) return -1;
        int first = 0;
        while (first < pat.Length && mask[first]) first++;
        if (first == pat.Length) return -1;
        byte f = pat[first];
        int last = hay.Length - pat.Length;
        for (int i = start; i <= last; i++)
        {
            if (hay[i + first] != f) continue;
            int j = 0;
            while (j < pat.Length && (mask[j] || hay[i + j] == pat[j])) j++;
            if (j == pat.Length) return i;
        }
        return -1;
    }

    // 몇 군데 있는지 (2 이상이면 2)
    static int CountOf(byte[] hay, byte[] pat, bool[] mask, out int pos)
    {
        pos = Find(hay, pat, mask, 0);
        if (pos < 0) return 0;
        return Find(hay, pat, mask, pos + 1) < 0 ? 1 : 2;
    }

    // "4c89??00" 같은 16진수 → 바이트와 ?? 자리 표시
    static byte[] Hex(string s, out bool[] mask)
    {
        s = s.Replace(" ", "");
        var b = new byte[s.Length / 2];
        mask = new bool[b.Length];
        for (int i = 0; i < b.Length; i++)
        {
            var t = s.Substring(i * 2, 2);
            if (t == "??") { mask[i] = true; continue; }
            b[i] = Convert.ToByte(t, 16);
        }
        return b;
    }

    static bool? DoPatterns(string gameDir, string file, List<string[]> list, List<string> record)
    {
        var rel = Rel(file); var path = Path.Combine(gameDir, rel);
        if (!File.Exists(path)) { Log("! " + file + " 없음 → 건너뜀"); return false; }
        var b = File.ReadAllBytes(path);
        var todo = new List<KeyValuePair<int, KeyValuePair<byte[], bool[]>>>();
        int done = 0;
        foreach (var c in list)
        {
            bool[] mo, mn;
            var o = Hex(c[3], out mo); var n = Hex(c[4], out mn);
            if (o.Length != n.Length) throw new Exception("패턴 길이가 다름: " + c[2]);
            int po, pn;
            int co = CountOf(b, o, mo, out po), cn = CountOf(b, n, mn, out pn);
            if (co == 1 && cn == 0) todo.Add(new KeyValuePair<int, KeyValuePair<byte[], bool[]>>(po, new KeyValuePair<byte[], bool[]>(n, mn)));
            else if (co == 0 && cn == 1) done++;
            else
            {
                Log("! " + file + ": 지원하지 않는 버전입니다 (" + c[2] + " 위치를 찾지 못함)");
                return false;
            }
        }
        if (todo.Count == 0) { Log("이미 적용: " + file + " 한글 표시 패치"); return null; }
        // ?? 자리는 그대로 두고 나머지만 씀
        foreach (var t in todo)
        {
            var nb = t.Value.Key; var nm = t.Value.Value;
            for (int i = 0; i < nb.Length; i++) if (!nm[i]) b[t.Key + i] = nb[i];
        }
        Backup(gameDir, rel, record);
        File.WriteAllBytes(path, b);
        Log("적용: " + file + " 한글 표시 패치 (" + todo.Count + "곳)");
        return true;
    }

    // ---------------------------------------------------------------- REGEX
    static bool? DoRegex(string gameDir, string file, List<string[]> list, List<string> record)
    {
        var rel = Rel(file); var path = Path.Combine(gameDir, rel);
        if (!File.Exists(path)) { Log("! " + file + " 없음 → 건너뜀"); return false; }
        var raw = File.ReadAllBytes(path);
        bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        var text = new UTF8Encoding(false).GetString(raw, bom ? 3 : 0, raw.Length - (bom ? 3 : 0));
        var orig = text;
        foreach (var c in list)
            text = Regex.Replace(text, c[3], c.Length > 4 ? c[4] : "", RegexOptions.IgnoreCase);
        var desc = list[0][2];
        if (text == orig) { Log("이미 적용: " + desc); return null; }
        Backup(gameDir, rel, record);
        var outb = new List<byte>();
        if (bom) outb.AddRange(new byte[] { 0xEF, 0xBB, 0xBF });
        outb.AddRange(new UTF8Encoding(false).GetBytes(text));
        File.WriteAllBytes(path, outb.ToArray());
        Log("적용: " + desc);
        return true;
    }

    // ---------------------------------------------------------------- DELETE / CLEAN
    // DELETE|파일|설명 — 백업 후 지움 (복원 때 백업에서 되살림)
    static bool? DoDelete(string gameDir, string[] c, List<string> record)
    {
        var rel = Rel(c[1]); var path = Path.Combine(gameDir, rel);
        if (!File.Exists(path)) return null;
        Backup(gameDir, rel, record);
        File.Delete(path);
        Log("백업 후 삭제: " + c[1] + (c.Length > 2 && c[2] != "" ? " (" + c[2] + ")" : ""));
        return true;
    }

    // CACHE|파일|설명 — 게임이 다시 만드는 캐시는 백업 없이 지움 (옛 캐시가 남으면 바뀐 문구가 안 보이거나 섞임)
    static void DoCache(string gameDir, string[] c)
    {
        try
        {
            var path = Path.Combine(gameDir, Rel(c[1]));
            if (!File.Exists(path)) return;
            File.Delete(path);
            Log("캐시 삭제: " + c[1] + (c.Length > 2 && c[2] != "" ? " (" + c[2] + ")" : ""));
        }
        catch (Exception ex) { Log("! 캐시 삭제 실패: " + c[1] + " (" + ex.Message + ")"); }
    }

    // CACHEALL|폴더이름|파일이름|설명 — 게임 폴더 전체에서 해당 캐시를 찾아 지움 (캠페인·확장팩마다 따로 있는 문구 캐시)
    static void DoCacheAll(string gameDir, string[] c)
    {
        int n = 0;
        try
        {
            foreach (var f in Directory.GetFiles(gameDir, c[2], SearchOption.AllDirectories))
            {
                var parent = Path.GetFileName(Path.GetDirectoryName(f));
                if (!string.Equals(parent, c[1], StringComparison.OrdinalIgnoreCase)) continue;
                try { File.Delete(f); n++; } catch (Exception ex) { Log("! 캐시 삭제 실패: " + f.Substring(gameDir.Length).TrimStart(Path.DirectorySeparatorChar) + " (" + ex.Message + ")"); }
            }
        }
        catch (Exception ex) { Log("! 캐시 찾기 실패: " + ex.Message); }
        if (n > 0) Log((c.Length > 3 && c[3] != "" ? c[3] : "캐시 삭제") + ": " + n + "개");
    }

    // CLEAN|기준폴더|폴더패턴|파일패턴|설명 — 게임 밖 캐시 삭제
    static void DoClean(string[] c)
    {
        try
        {
            var root = Environment.ExpandEnvironmentVariables(c[1]);
            if (!Directory.Exists(root)) return;
            int n = 0;
            foreach (var d in Directory.GetDirectories(root, c[2]))
                foreach (var f in Directory.GetFiles(d, c[3]))
                {
                    try { File.Delete(f); n++; } catch (Exception ex) { Log("! 지우지 못함: " + Path.GetFileName(f) + " (" + ex.Message + ")"); }
                }
            if (n > 0) Log((c.Length > 4 && c[4] != "" ? c[4] : "캐시 삭제") + ": " + n + "개");
        }
        catch (Exception ex) { Log("! 캐시 삭제 실패: " + ex.Message); }
    }

    // BYTES|파일|원본MD5|결과MD5|설명|오프셋:원래>새값 ...
    static bool? DoBytes(string gameDir, string[] c, List<string> record)
    {
        var rel = Rel(c[1]); var path = Path.Combine(gameDir, rel);
        if (!File.Exists(path)) { Log("! " + c[1] + " 없음 → 건너뜀"); return false; }
        var h = Md5(path);
        if (h == c[3]) { Log("이미 적용: " + c[4]); return null; }
        if (h != c[2]) { Log("! 버전이 달라 건너뜀: " + c[4]); return false; }
        var b = File.ReadAllBytes(path);
        foreach (var e in c[5].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var a = e.Split(new[] { ':', '>' });
            int off = Convert.ToInt32(a[0], 16);
            byte o = Convert.ToByte(a[1], 16), n = Convert.ToByte(a[2], 16);
            if (b[off] != o) throw new Exception(string.Format("0x{0:X} 바이트가 예상과 다름", off));
            b[off] = n;
        }
        if (Md5(b) != c[3]) throw new Exception("고친 결과 확인 실패");
        Backup(gameDir, rel, record);
        File.WriteAllBytes(path, b);
        Log("적용: " + c[4]);
        return true;
    }

    // REPLACE|파일|원본MD5|kjdata/파일|설명
    static bool? DoReplace(string gameDir, string[] c, ZipArchive zip, List<string> record)
    {
        var rel = Rel(c[1]); var path = Path.Combine(gameDir, rel);
        var e = zip.GetEntry(c[3]);
        if (e == null) throw new Exception("설치기 안에 " + c[3] + " 없음");
        var data = ReadEntry(e);
        if (!File.Exists(path)) { Log("! " + c[1] + " 없음 → 건너뜀"); return false; }
        var h = Md5(path);
        if (h == Md5(data)) { Log("이미 적용: " + c[4]); return null; }
        if (h != c[2]) { Log("! 버전이 달라 건너뜀: " + c[4]); return false; }
        Backup(gameDir, rel, record);
        File.WriteAllBytes(path, data);
        Log("적용: " + c[4]);
        return true;
    }

    // KVADD|파일|토큰|값 — 같은 파일 줄을 모아 두었다가 한 번에 씀
    static readonly Dictionary<string, List<KeyValuePair<string, string>>> kvPending = new Dictionary<string, List<KeyValuePair<string, string>>>();
    static bool? DoKvAdd(string gameDir, string[] c, List<string> record)
    {
        var rel = Rel(c[1]);
        if (!kvPending.ContainsKey(rel)) kvPending[rel] = new List<KeyValuePair<string, string>>();
        kvPending[rel].Add(new KeyValuePair<string, string>(c[2], c.Length > 3 ? c[3] : ""));
        return null;
    }

    static void FlushKv(string gameDir, List<string> record, ref int count)
    {
        foreach (var kv in kvPending)
        {
            var path = Path.Combine(gameDir, kv.Key);
            if (!File.Exists(path)) continue;
            var b = File.ReadAllBytes(path);
            if (b.Length < 2 || b[0] != 0xFF || b[1] != 0xFE) { Log("! " + kv.Key + ": UTF-16 파일이 아니라 건너뜀"); continue; }
            var text = Encoding.Unicode.GetString(b, 2, b.Length - 2);
            var add = new StringBuilder();
            foreach (var t in kv.Value)
                if (text.IndexOf("\"" + t.Key + "\"", StringComparison.OrdinalIgnoreCase) < 0)
                    add.Append("\r\n        //# " + t.Key + " (보완)\r\n        \"" + t.Key + "\" \"" + t.Value + "\"\r\n");
            if (add.Length == 0) continue;
            int last = text.LastIndexOf('}');
            int close = last > 0 ? text.LastIndexOf('}', last - 1) : -1;
            if (close < 0) { Log("! " + kv.Key + ": 형식을 알 수 없어 건너뜀"); continue; }
            Backup(gameDir, kv.Key, record);
            text = text.Substring(0, close).TrimEnd(' ', '\t') + add.ToString().TrimStart('\r', '\n') + "    " + text.Substring(close);
            var outb = new List<byte> { 0xFF, 0xFE };
            outb.AddRange(Encoding.Unicode.GetBytes(text));
            File.WriteAllBytes(path, outb.ToArray());
            Log("빠진 문구 추가: " + kv.Key);
            count++;
        }
        kvPending.Clear();
    }

    // LEGACY|폴더|지울파일;지울파일 — 예전 bat 패치가 남긴 백업으로 원본을 되돌림
    static void Legacy(string gameDir, string[] c)
    {
        var bdir = Path.Combine(gameDir, Rel(c[1]));
        if (!Directory.Exists(bdir)) return;
        Log("예전 패치(" + c[1] + ")를 먼저 되돌립니다...");
        foreach (var f in Directory.GetFiles(bdir, "*", SearchOption.AllDirectories))
        {
            var rel = f.Substring(bdir.Length).TrimStart(Path.DirectorySeparatorChar);
            File.Copy(f, Path.Combine(gameDir, rel), true);
        }
        if (c.Length > 2)
            foreach (var d in c[2].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = Path.Combine(gameDir, Rel(d.Trim()));
                if (File.Exists(p)) File.Delete(p);
            }
        Directory.Delete(bdir, true);
    }

    // ---------------------------------------------------------------- 복원
    public static bool Restore(string gameDir)
    {
        if (IsGameRunning()) { Log("! 게임이 실행 중입니다. 게임을 끄고 다시 시도하세요."); return false; }
        var rp = RecordPath(gameDir);
        if (!File.Exists(rp)) { Log("패치되어 있지 않습니다. (복원 불필요)"); return true; }
        int ok = 0, miss = 0;
        foreach (var line in File.ReadAllLines(rp).Skip(1))
        {
            if (line.Length < 3) continue;
            var path = Path.Combine(gameDir, Rel(line.Substring(2)));
            if (line[0] == 'B')
            {
                var bak = path + BackupExt;
                if (File.Exists(bak)) { File.Copy(bak, path, true); File.Delete(bak); ok++; }
                else miss++;
            }
            else if (line[0] == 'N')
            {
                if (File.Exists(path)) File.Delete(path);
                ok++;
            }
        }
        File.Delete(rp);
        // 게임 밖 캐시도 지워서 원래 글꼴로 다시 만들게 함
        try
        {
            using (var zip = OpenPatch())
            {
                var cmds = ReadCommands(zip);
                foreach (var c in cmds.Where(c => c[0] == "CACHE")) DoCache(gameDir, c);
                foreach (var c in cmds.Where(c => c[0] == "CACHEALL")) DoCacheAll(gameDir, c);
                foreach (var c in cmds.Where(c => c[0] == "CLEAN")) DoClean(c);
            }
        }
        catch { }
        Log(ok + "개 파일을 원래대로 되돌렸습니다.");
        if (miss > 0) Log("! 백업이 없는 파일 " + miss + "개: GOG/스팀에서 게임 파일 검사(복구)를 해 주세요.");
        return miss == 0;
    }
}
