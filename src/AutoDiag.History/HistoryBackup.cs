using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace AutoDiag.History;

public record BackupReceipt(string Path,long Bytes,string Sha256,int SchemaVersion,string Privacy);
public record BackupInspection(int SchemaVersion,string Integrity,string Privacy);

// Snapshot the SQLite database, not its individual files (which may have WAL data).
// Never restore over an active or existing database. No vehicle access.
public static class HistoryBackup
{
    private static SqliteConnection Open(string path,SqliteOpenMode mode)
    {
        var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Mode=mode,Pooling=false,ForeignKeys=true,DefaultTimeout=5}.ToString());
        try{c.Open();return c;}catch{c.Dispose();throw;}
    }
    private static string[] Schema(SqliteConnection c)
    {
        using var cmd=c.CreateCommand();cmd.CommandText="SELECT type,name,tbl_name,sql FROM sqlite_master WHERE name NOT LIKE 'sqlite_%' ORDER BY type,name";
        using var r=cmd.ExecuteReader();var rows=new List<string>();while(r.Read())rows.Add(string.Join("\n",r.GetString(0),r.GetString(1),r.GetString(2),r.IsDBNull(3)?"":r.GetString(3)));return rows.ToArray();
    }
    private static BackupInspection Inspect(SqliteConnection c)
    {
        using var cmd=c.CreateCommand();cmd.CommandText="PRAGMA user_version";if(Convert.ToInt32(cmd.ExecuteScalar())!=1)throw new InvalidDataException("Nicht unterstütztes Backup-Schema.");
        cmd.CommandText="PRAGMA integrity_check";using(var r=cmd.ExecuteReader()){if(!r.Read()||r.GetString(0)!="ok"||r.Read())throw new InvalidDataException("SQLite-Integritätsprüfung fehlgeschlagen.");}
        using var reference=Open(":memory:",SqliteOpenMode.ReadWriteCreate);
        using(var setup=reference.CreateCommand()){
            using var stream=typeof(HistoryStore).Assembly.GetManifestResourceStream("AutoDiag.History.schema.sql")??throw new InvalidOperationException("Schema fehlt.");using var reader=new StreamReader(stream);setup.CommandText=reader.ReadToEnd();setup.ExecuteNonQuery();
        }
        if(!Schema(c).SequenceEqual(Schema(reference)))throw new InvalidDataException("Unbekannte Datenbankstruktur; keine Wiederherstellung.");
        cmd.CommandText="PRAGMA foreign_key_check";using(var r=cmd.ExecuteReader()){if(r.Read())throw new InvalidDataException("Fremdschlüsselprüfung fehlgeschlagen.");}
        return new(1,"ok","private-unencrypted; structural validation only");
    }
    public static BackupInspection Verify(string path)
    {
        using var c=Open(Path.GetFullPath(path),SqliteOpenMode.ReadOnly);return Inspect(c);
    }
    public static BackupReceipt Copy(string source,string destination)
    {
        source=Path.GetFullPath(source);destination=Path.GetFullPath(destination);
        if(string.Equals(source,destination,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))throw new IOException("Quelle und Ziel müssen unterschiedlich sein.");
        foreach(var suffix in new[]{"","-wal","-shm","-journal"})if(File.Exists(destination+suffix)||Directory.Exists(destination+suffix))throw new IOException("Ziel oder SQLite-Nebendatei existiert bereits.");
        if(!File.Exists(source))throw new FileNotFoundException("Quelldatenbank fehlt.");
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
        // Exclusive reservation; final rename uses no-overwrite semantics.
        using(File.Open(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
        try{
            using(var src=Open(source,SqliteOpenMode.ReadOnly))using(var dst=Open(temp,SqliteOpenMode.ReadWrite)){
                src.BackupDatabase(dst);Inspect(dst);
                // Ensure the copy is self-contained before closing and renaming.
                using var cmd=dst.CreateCommand();cmd.CommandText="PRAGMA journal_mode=DELETE";
                if(!string.Equals(Convert.ToString(cmd.ExecuteScalar()),"delete",StringComparison.OrdinalIgnoreCase))throw new IOException("Backup konnte nicht in Einzeldatei-Modus gebracht werden.");
            }
            var size=new FileInfo(temp).Length;string hash;
            using(var f=File.OpenRead(temp))hash=Convert.ToHexString(SHA256.HashData(f));
            File.Move(temp,destination,false);
            return new(destination,size,hash,1,"private-unencrypted; do not share");
        }finally{foreach(var suffix in new[]{"","-wal","-shm","-journal"})if(File.Exists(temp+suffix))File.Delete(temp+suffix);}
    }
    public static BackupReceipt BeforeDeletion(string source)
    {
        var folder=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source))!,"backups");
        return Copy(source,Path.Combine(folder,$"before-delete-{DateTime.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}.db"));
    }
}
