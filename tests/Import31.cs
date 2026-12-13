using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.VisualBasic.FileIO;
using HockeyOffice;

// Host-side staging tool. No mutating Career or Player API is used by this reader.
internal sealed class Import31
{
    internal const string Positions="player_id,season,as_of,LW,C,RW,LD,RD,G,shoots,catches";
    internal const string Skills="player_id,season,as_of,key,value,method,confidence,source_id";
    internal const string Sources="source_id,source_season,observed_on,precision,reference,basis";
    const string ArchiveBase="F61844C4F30AB45511928A087777FB44BD6D384F85F7040ABB1011544533277E";
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    internal readonly List<string> Issues=new List<string>();
    internal readonly List<string> Diff=new List<string>();
    internal readonly Dictionary<string,string[]> Staged=new Dictionary<string,string[]>(StringComparer.Ordinal);
    internal readonly Dictionary<string,string[]> Evidence=new Dictionary<string,string[]>(StringComparer.Ordinal);
    internal readonly Dictionary<string,string[]> Estimates=new Dictionary<string,string[]>(StringComparer.Ordinal);
    readonly Dictionary<string,Player> roster;
    readonly HashSet<string> first;
    readonly string mode;
    string context;
    internal Import31(Career c,string mode)
    {
        if(mode!="strict" && mode!="archive") throw new ArgumentException("Укажите strict или archive.");
        if(c.Day!=0) throw new InvalidDataException("Проверка возможна только на эталоне первого дня.");
        roster=c.Everyone31().ToDictionary(p=>p.Id,StringComparer.Ordinal);
        first=new HashSet<string>(c.Players.Where(p=>p.Team>=0).Select(p=>p.Id),StringComparer.Ordinal);
        this.mode=mode;
    }
    void Require(bool ok,string what) { if(!ok) Issues.Add(context+" · "+what); }
    static string Hash(byte[] bytes)
    {
        using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    void Rows(string path,string schema,Action<string[]> accept,string sha=null)
    {
        string file=Path.GetFileName(path);
        context=file;
        try
        {
            byte[] data=File.ReadAllBytes(path);
            if(sha!=null && Hash(data)!=sha) { Require(false,"не та версия или режим"); return; }
            using(var parser=new TextFieldParser(new StringReader(Utf8.GetString(data).TrimStart('\uFEFF'))))
            {
                parser.Delimiters=new[]{","};parser.TrimWhiteSpace=false;parser.HasFieldsEnclosedInQuotes=true;
                var header=schema.Split(',');
                if(parser.EndOfData || !parser.ReadFields().SequenceEqual(header)) { Require(false,"названия столбцов");return; }
                while(!parser.EndOfData)
                {
                    context=file+" "+parser.LineNumber;
                    var row=parser.ReadFields();
                    if(row==null || row.Length!=header.Length) { Require(false,"число столбцов");continue; }
                    if(row[0].Trim()!=row[0] || row[0].Length==0 || row[0].Any(char.IsControl))
                    { Require(false,"пустой или недопустимый ID");continue; }
                    context+=" "+row[0];
                    if(schema!=Sources && (row[1]!="2026/27" || row[2]!="2026-08-01"))
                    { Require(false,"неверный сезон или дата"); continue; }
                    accept(row);
                }
            }
        }
        catch(Exception ex) when(ex is IOException || ex is DecoderFallbackException || ex is MalformedLineException || ex is UnauthorizedAccessException)
        { Require(false,"ошибка чтения "+ex.GetType().Name); }
    }
    void ReadPositions(string path,bool delta=false,string digest=null)
    {
        var seen=new HashSet<string>(StringComparer.Ordinal);
        Rows(path,Positions,row=>{
            var id=row[0];
            if(!seen.Add(id)) { Require(false,"повтор позиции");return; }
            for(int i=3;i<9;i++) Require(row[i]=="" || (row[i].Length==1 && "0123".Contains(row[i])),"уровень "+Skills31.Slots[i-3]);
            Require(Skills31.Hand(row[9]) && Skills31.Hand(row[10]),"сторона");
            if(!delta) { Staged.Add(id,row); return; }
            string[] old;
            if(!Staged.TryGetValue(id,out old)) { Require(false,"дельта без основы");return; }
            for(int i=3;i<11;i++) if(row[i]!="")
            {
                if(old[i]!="") { Require(old[i]==row[i],"конфликт "+Positions.Split(',')[i]);continue; }
                old[i]=row[i]; Diff.Add(id+",fill,"+Positions.Split(',')[i]);
            }
        },digest);
    }
    static bool Role(string[] row) { return row.Skip(3).Take(6).Any(x=>x=="1" || x=="2" || x=="3"); }
    void CrossCheck()
    {
        foreach(var row in Staged.Values)
        {
            var id=row[0];
            context="position-fit "+id;
            if(!roster.ContainsKey(id))
            {
                if(AgentData.Rows.ContainsKey(id) && int.Parse(AgentData.Rows[id][13])>0)
                { Diff.Add(id+",deferred,FA");Require(!row.Skip(3).Any(x=>x!=""),"данные до появления"); }
                else Require(false,"неизвестный ID");
                continue;
            }
            if(id==Skills31.Hold)
            { Diff.Add(id+",excluded,HOLD");Require(!row.Skip(3).Any(x=>x!=""),"запрещено на HOLD"); continue; }
            bool goalie=roster[id].Position=="Вратарь";
            Require(row[goalie?9:10]=="","хват или ловушка другого класса");
            Require(goalie ? !row.Skip(3).Take(5).Any(x=>x!="" && x!="0") : row[8]=="" || row[8]=="0","роль другого класса");
            Require(id!="sim100168" || row[9]=="","спорный хват");
            if(!Role(row)) Diff.Add(id+",missing,role");
        }
        foreach(string id in roster.Keys.Except(Staged.Keys)) Diff.Add(id+",missing,player");
    }
    internal void Package(string directory)
    {
        if(new DirectoryInfo(directory).Name!=mode) { Require(false,"несовпадение режима");return; }
        ReadPositions(Path.Combine(directory,"position-fit.csv"));
        CrossCheck();
        Rows(Path.Combine(directory,"sources.csv"),Sources,row=>{
            if(Evidence.ContainsKey(row[0])) { Require(false,"повтор источника");return; }
            Evidence.Add(row[0],row);
            DateTime d;
            int y;
            bool season=row[1].Length==7 && row[1][4]=='/' && int.TryParse(row[1].Substring(0,4),out y) &&
                y>=1900 && y<=2026 && row[1].Substring(5)==((y+1)%100).ToString("00") && (row[3]!="season" || y<2026);
            Require(season,"сезон источника");
            bool date=row[3]=="day" && DateTime.TryParseExact(row[2],"yyyy-MM-dd",CultureInfo.InvariantCulture,
                DateTimeStyles.None,out d) && d<=new DateTime(2026,8,1);
            Require(date || mode=="archive" && row[3]=="season" && row[2]=="","дата или точность");
            Require(!String.IsNullOrWhiteSpace(row[4]) && !String.IsNullOrWhiteSpace(row[5]),"ссылка и основание обязательны");
        });
        Rows(Path.Combine(directory,"skills-start.csv"),Skills,row=>{
            string id=row[0],key=row[3];
            Player p;
            if(!roster.TryGetValue(id,out p) || id==Skills31.Hold || !Staged.ContainsKey(id))
            { Require(false,"ID отсутствует или заблокирован"); return; }
            Require(p.Profile31.Keys.Any(def=>def.Key==key),"неизвестный навык или класс "+key);
            int n;
            Require(int.TryParse(row[4],NumberStyles.None,CultureInfo.InvariantCulture,out n) && n>=1 && n<=99,"значение 1–99");
            Require(new[]{"observed","estimated","prior"}.Contains(row[5]),"метод");
            Require(new[]{"high","medium","low"}.Contains(row[6]),"уверенность");
            Require(Evidence.ContainsKey(row[7]),"неизвестный источник");
            string signature=id+"\t"+key;
            if(Estimates.ContainsKey(signature)) Require(false,"повтор ключа "+key);
            else
            {
                Estimates.Add(signature,row);
                var def=p.Profile31.Keys.SingleOrDefault(k=>k.Key==key);
                if(def!=null && n>=1 && n<=99)
                {
                    int old=p.Profile31.Points[def.Index];
                    Diff.Add(id+","+(old==n?"same":"proposed")+","+key+" "+old+" -> "+n);
                }
            }
        });
    }
    internal void Opening(string root,string output)
    {
        bool archive=mode=="archive";
        ReadPositions(Path.Combine(root,"Research-G3","opening",archive?"position-fit.csv":"dated-only.csv"),false,
            archive?ArchiveBase:"CA4CA82646DC62D5AD6F3E94F9B9A07534D0E1D6EB92454CD6E9EF0C11DFCBBC");
        int before=Staged.Values.Count(row=>first.Contains(row[0]) && Role(row));
        ReadPositions(Path.Combine(root,"G3-Addendum","package",archive?"reconstructed-delta.csv":"dated-delta.csv"),true,
            archive?"460DB4F9426443FEDE19EDF0973550E4742CD21A1DADA8F4A62527BA76697EE0":"A50EC97A51DB10C05770F33E1737BEDA2D8F5088C199C6E99EC87438C494B70C");
        int after=Staged.Values.Count(row=>first.Contains(row[0]) && Role(row));
        Require(Staged.Count==2496 && first.Count==554 && before==(archive?341:65) && after==(archive?373:97),"неожиданный охват");
        CrossCheck();
        Console.WriteLine("{0}: keys={1} KHL={2}->{3}/554 all roles={4} shoots={5} catches={6} delta fields={7}",mode,Staged.Count,
            before,after,Staged.Values.Count(Role),Staged.Values.Count(r=>r[9]!=""),Staged.Values.Count(r=>r[10]!=""),Diff.Count(x=>x.Contains(",fill,")));
        if(Issues.Count>0) return;
        var lines=Staged.Values.Where(r=>roster.ContainsKey(r[0]) && r[0]!=Skills31.Hold && r.Skip(3).Any(x=>x!=""))
            .OrderBy(r=>r[0],StringComparer.Ordinal).Select(r=>r[0]+"|"+string.Concat(r.Skip(3).Select(x=>x==""?"?":x)));
        var bytes=Utf8.GetBytes("HO31|"+mode+"|2026/27|2026-08-01\n"+string.Join("\n",lines)+"\n");
        Console.WriteLine("host only "+Hash(bytes));
        File.WriteAllBytes(Path.Combine(output,"opening.ho31"),bytes);
    }
    public static int Main(string[] args)
    {
        if(args.Length!=3) { Console.WriteLine("opening|package inputRoot outputRoot");return 2; }
        var c=Career.New(0,42191);
        bool success=true;
        foreach(var mode in new[]{"strict","archive"})
        {
            string src=Path.Combine(args[1],mode);
            if(args[0]=="package" && !Directory.Exists(src))
            { if(!Directory.Exists(Path.Combine(args[1],mode=="strict"?"archive":"strict"))) return 2;continue; }
            var output=Directory.CreateDirectory(Path.Combine(args[2],mode)).FullName;
            var stage=new Import31(c,mode);
            if(args[0]=="opening") stage.Opening(args[1],output);
            else if(args[0]=="package") stage.Package(src);
            else return 2;
            File.WriteAllLines(Path.Combine(output,"diff.csv"),new[]{"player_id,action,field"}.Concat(stage.Diff),Utf8);
            File.WriteAllLines(Path.Combine(output,"errors.txt"),stage.Issues,Utf8);
            Console.WriteLine("{0}: skills={1} sources={2} errors={3}",mode,stage.Estimates.Count,stage.Evidence.Count,stage.Issues.Count);
            foreach(string issue in stage.Issues.Take(6)) Console.WriteLine(issue);
            success &= stage.Issues.Count==0;
        }
        return success?0:1;
    }
}
