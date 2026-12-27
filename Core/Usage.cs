using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization.Json;

namespace UsageTracking {

// Keep serialized JSON names compatible with provider reports and existing WPF settings.
#pragma warning disable CA1707
 public class Sample { public double used_percent { get; set; } public long resets_at { get; set; } public int window_minutes { get; set; } public DateTime stamp { get; set; } }

#pragma warning restore CA1707
public static class Providers {

// Keep serialized JSON names compatible with provider reports and existing WPF settings.
#pragma warning disable CA1707
 public class WindowData {public double? used_percent { get; set; } public long resets_at { get; set; } public int window_minutes { get; set; }}
 public class ClaudeData {public double? used_percentage { get; set; } public long resets_at { get; set; } public string timestamp { get; set; }}
#pragma warning restore CA1707
 static T Read<T>(string line){
  using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(line)))
   return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
 }
 static Sample Make(double? used,long reset,string stamp){
  if(!used.HasValue || !(used>=0 && used<=100) || reset<=0)return null;
  DateTimeOffset.FromUnixTimeSeconds(reset);
  return new Sample{used_percent=used.Value,resets_at=reset,stamp=DateTimeOffset.Parse(stamp,System.Globalization.CultureInfo.InvariantCulture).UtcDateTime,window_minutes=10080};
 }
 public static Sample ParseClaude(string line){
  try{
   var c=Read<ClaudeData>(line);
   return Make(c.used_percentage,c.resets_at,c.timestamp);
  }catch{return null;}
 }
 public static Sample ReadClaude(){
  string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".limitloom","claude.json");
  if(!File.Exists(path))return null;
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   if(f.Length>4096)return null;
   using(var reader=new StreamReader(f))return ParseClaude(reader.ReadToEnd());
  }
 }
 static string home=Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");

// Keep serialized JSON names compatible with provider reports and existing WPF settings.
#pragma warning disable CA1707
 public class Limits {public string limit_id { get; set; } public WindowData primary { get; set; } public WindowData secondary { get; set; }}
 public class Payload {public string type { get; set; } public Limits rate_limits { get; set; }}
 public class Record {public string timestamp { get; set; } public Payload payload { get; set; }}
#pragma warning restore CA1707
 public static Sample Parse(string line){
 if(!line.Contains("\"token_count\"")||!line.Contains("\"rate_limits\""))return null;
 try{
 var r=Read<Record>(line);
 if(r.payload.type!="token_count" || r.payload.rate_limits.limit_id!="codex")return null;
 var l=r.payload.rate_limits;
 var s=new[]{l.primary,l.secondary}.FirstOrDefault(a=>a!=null&&a.window_minutes==10080&&a.resets_at>0&&a.used_percent>=0&&a.used_percent<=100);
 return s==null ? null : Make(s.used_percent,s.resets_at,r.timestamp);
 }catch{return null;}
 }
 // Windows writers can append while the last-write timestamp remains unchanged.
 // Retain only file metadata in memory so resumed conversations get priority.
 static Dictionary<string,Tuple<long,DateTime>> metadata=new Dictionary<string,Tuple<long,DateTime>>();
 static readonly object scanLock=new object();

 static DirectoryInfo[] DatedFolders(DirectoryInfo parent,string pattern){
 try{return parent.GetDirectories(pattern);}
 catch(IOException){return Array.Empty<DirectoryInfo>();}
 catch(UnauthorizedAccessException){return Array.Empty<DirectoryInfo>();}
 }

 static FileInfo[] SessionFiles(DirectoryInfo day){
 try{return day.GetFiles("rollout-*.jsonl");}
 catch(IOException){return Array.Empty<FileInfo>();}
 catch(UnauthorizedAccessException){return Array.Empty<FileInfo>();}
 }

 public static Sample ReadLatest(DateTime since){
 lock(scanLock){
 Sample best=null;
 var root=new DirectoryInfo(Path.Combine(home,"sessions"));
 if(!root.Exists)return null;
 var days=root.GetDirectories("20??").SelectMany(y=>DatedFolders(y,"??")).SelectMany(m=>DatedFolders(m,"??"));
 var files=days.SelectMany(SessionFiles).OrderByDescending(f=>f.LastWriteTimeUtc).ToArray();
 var next=new Dictionary<string,Tuple<long,DateTime>>();
 var candidates=new List<FileInfo>();
 foreach(var file in files){
 long length;
 try{length=file.Length;}
 catch(IOException){continue;}
 catch(UnauthorizedAccessException){continue;}
 Tuple<long,DateTime> old;
 var current=Tuple.Create(length,file.LastWriteTimeUtc);
 bool changed=metadata.TryGetValue(file.FullName,out old) ? !current.Equals(old) : metadata.Count>0;
 next[file.FullName]=current;
 if(changed || (next.Count<=24 && (metadata.Count==0 || since==DateTime.MinValue)))
     candidates.Add(file);
 }
 bool read=false,failed=false;
 byte[] buffer=null;
 foreach(var f in candidates){
 try{
 var sample=ReadTail(f,ref buffer);
 read=true;
 if(sample!=null && sample.stamp>since){best=sample;since=sample.stamp;}
 }catch(IOException){failed=true;next[f.FullName]=Tuple.Create(-1L,DateTime.MinValue);}
 catch(UnauthorizedAccessException){failed=true;next[f.FullName]=Tuple.Create(-1L,DateTime.MinValue);}
 }
 metadata=next;
 if(failed && !read)throw new IOException("No readable Codex sessions");
 return best;
 }
 }

 // Parse complete UTF-8 lines backwards. Keep the partial line at the end
 // of a growing buffer instead of decoding and concatenating it on every read.
 static Sample ReadTail(FileInfo file,ref byte[] buffer){
    const int block=65536, limit=4194304;
    using(var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
        long end=stream.Length, floor=Math.Max(0,end-limit);
        if(buffer==null)buffer=new byte[block];
        int carry=0;
        while(end>floor){
            int size=(int)Math.Min(end-floor,block);
            if(size+carry>buffer.Length){
                var larger=new byte[Math.Min(limit,buffer.Length*2)];
                Buffer.BlockCopy(buffer,buffer.Length-carry,larger,larger.Length-carry,carry);
                buffer=larger;
            }
            int start=buffer.Length-carry-size;
            end-=size;
            stream.Position=end;
            for(int read=0;read<size;){
                int n=stream.Read(buffer,start+read,size-read);
                if(n==0)throw new EndOfStreamException();
                read+=n;
            }
            int lineEnd=buffer.Length;
            for(int pos=start+size-1;pos>=start;pos--){
                if(buffer[pos]!=10)continue;
                var match=ParseLine(buffer,pos+1,lineEnd);
                if(match!=null)return match;
                lineEnd=pos;
            }
            carry=lineEnd-start;
            if(end==0)return ParseLine(buffer,start,lineEnd);
            if(carry>0 && lineEnd!=buffer.Length)
                Buffer.BlockCopy(buffer,start,buffer,buffer.Length-carry,carry);
        }
    }
    return null;
 }

 static readonly byte[] token=Encoding.ASCII.GetBytes("\"token_count\"");
 static Sample ParseLine(byte[] data,int start,int end){
    while(start<end && (data[start]==32 || data[start]==9))start++;
    if(start>=end || data[start]!=123)return null;
    for(int i=start;i<=end-token.Length;i++){
        if(data[i]!=token[0])continue;
        int j=1;
        while(j<token.Length && data[i+j]==token[j])j++;
        if(j==token.Length)return Parse(Encoding.UTF8.GetString(data,start,end-start));
    }
    return null;
 }
}
}
