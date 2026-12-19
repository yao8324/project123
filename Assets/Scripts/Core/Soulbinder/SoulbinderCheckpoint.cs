using System;
using System.IO;
using UnityEngine;
namespace ArcaneArchive.Soulbinder {
 [Serializable] public sealed class SoulbinderRecord {public int version=1;public bool bossDefeated;public string decision="Pending";public int assistTokens;public bool assisted;}
 public static class SoulbinderCheckpoint {
  public static bool Valid(SoulbinderRecord r)=>r!=null&&r.version==1&&r.bossDefeated&&(r.decision=="Pending"||r.decision=="Contain"||r.decision=="Contract")&&(!r.assisted||r.decision=="Contract")&&r.assistTokens==(r.decision=="Contract"&&!r.assisted?1:0);
  internal static SoulbinderRecord ForStory(string folder)
  {
   if(string.IsNullOrEmpty(folder))return null;
   var path=ArcaneArchive.Core.LibraryDataPaths.ReadPath(Path.Combine(folder,"soulbinder-v2.json"));
   return Read(path,out var record,out _)?record:null;
  }

  internal static bool TryAssist(string folder, out string error)
  {
   error=null;
   var record=ForStory(folder);
   if(record==null || record.assistTokens!=1)return false;
   record.assisted=true;
   record.assistTokens=0;
   return Write(Path.Combine(folder,"soulbinder-v2.json"),record,out error);
  }
  public static bool Read(string path,out SoulbinderRecord r,out string error){r=null;error=null;try{if(!File.Exists(path))return false;r=JsonUtility.FromJson<SoulbinderRecord>(File.ReadAllText(path));if(!Valid(r))throw new InvalidDataException("存档格式不匹配");return true;}catch(Exception e){r=null;error=e.Message;return false;}}
  public static bool Write(string path,SoulbinderRecord r,out string error){error=null;try{if(!Valid(r))throw new InvalidDataException("存档状态无效");Directory.CreateDirectory(Path.GetDirectoryName(path));var tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(r,true));if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);return true;}catch(Exception e){error=e.Message;return false;}}
 }
}
