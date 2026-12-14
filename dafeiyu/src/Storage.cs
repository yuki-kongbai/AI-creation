using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Dafeiyu;

public sealed record Message(string Role, string Content);
public sealed class Settings
{
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "";
    public string EncryptedKey { get; set; } = "";
    public bool Topmost { get; set; } = true;
    public bool Proactive { get; set; }
    public bool AutoStart { get; set; }
    public double PetScale { get; set; } = 1;
    public double X { get; set; } = -1;
    public double Y { get; set; } = -1;
    public string GetKey() => string.IsNullOrEmpty(EncryptedKey) ? "" : Secret.Unseal(EncryptedKey);
    public void SetKey(string value) => EncryptedKey = string.IsNullOrEmpty(value) ? "" : Secret.Seal(value);
}

public sealed class Store : IDisposable
{
    public static string DefaultDirectory => Environment.GetEnvironmentVariable("DAFEIYU_DATA_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dafeiyu");
    readonly string directory;
    IntPtr db;
    public Store(string? path = null)
    {
        directory = path ?? DefaultDirectory;
        Directory.CreateDirectory(directory);
        Check(sqlite3_open(Utf8(Path.Combine(directory, "chat.db")), out db));
        Execute("CREATE TABLE IF NOT EXISTS messages(id INTEGER PRIMARY KEY, role TEXT NOT NULL, content TEXT NOT NULL, created TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP)");
    }
    public Settings LoadSettings()
    {
        var path = Path.Combine(directory, "settings.json");
        return File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new() : new();
    }
    public void SaveSettings(Settings settings)
    {
        var path = Path.Combine(directory, "settings.json");
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }
    public void Add(Message message)
    {
        var stmt = Prepare("INSERT INTO messages(role,content) VALUES (?,?)");
        try
        {
            Check(sqlite3_bind_text(stmt, 1, Utf8(message.Role), -1, new IntPtr(-1)));
            Check(sqlite3_bind_text(stmt, 2, Utf8(message.Content), -1, new IntPtr(-1)));
            var rc = sqlite3_step(stmt);
            if (rc != 101) Check(rc);
        }
        finally { sqlite3_finalize(stmt); }
    }
    public List<Message> ReadAll()
    {
        var result = new List<Message>();
        var stmt = Prepare("SELECT role,content FROM messages ORDER BY id");
        try
        {
            int rc;
            while ((rc = sqlite3_step(stmt)) == 100)
                result.Add(new(Marshal.PtrToStringUTF8(sqlite3_column_text(stmt, 0)) ?? "", Marshal.PtrToStringUTF8(sqlite3_column_text(stmt, 1)) ?? ""));
            if (rc != 101) Check(rc);
        }
        finally { sqlite3_finalize(stmt); }
        return result;
    }
    public void Clear() => Execute("DELETE FROM messages");
    void Execute(string sql)
    {
        var stmt = Prepare(sql);
        try { var rc = sqlite3_step(stmt); if (rc != 101) Check(rc); }
        finally { sqlite3_finalize(stmt); }
    }
    IntPtr Prepare(string sql) { Check(sqlite3_prepare_v2(db, Utf8(sql), -1, out var stmt, IntPtr.Zero)); return stmt; }
    void Check(int rc) { if (rc != 0) throw new IOException("聊天记录读写失败：" + Marshal.PtrToStringUTF8(sqlite3_errmsg(db))); }
    static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s + "\0");
    public void Dispose() { if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; } }
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open(byte[] filename, out IntPtr db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int bytes, out IntPtr stmt, IntPtr tail);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] value, int bytes, IntPtr destructor);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr stmt, int index);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_errmsg(IntPtr db);
}

static class Secret
{
    [StructLayout(LayoutKind.Sequential)] struct Blob { public int Length; public IntPtr Data; }
    public static string Seal(string value) => Convert.ToBase64String(Transform(Encoding.UTF8.GetBytes(value), true));
    public static string Unseal(string value) => Encoding.UTF8.GetString(Transform(Convert.FromBase64String(value), false));
    static byte[] Transform(byte[] bytes, bool protect)
    {
        var input = new Blob { Length = bytes.Length, Data = Marshal.AllocHGlobal(bytes.Length) };
        var output = new Blob();
        try
        {
            Marshal.Copy(bytes, 0, input.Data, bytes.Length);
            bool ok = protect ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output)
                              : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output);
            if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            var result = new byte[output.Length]; Marshal.Copy(output.Data, result, 0, output.Length); return result;
        }
        finally { Marshal.FreeHGlobal(input.Data); if (output.Data != IntPtr.Zero) LocalFree(output.Data); }
    }
    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CryptProtectData(ref Blob input, string? description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
    [DllImport("crypt32.dll", SetLastError = true)] static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr memory);
}
