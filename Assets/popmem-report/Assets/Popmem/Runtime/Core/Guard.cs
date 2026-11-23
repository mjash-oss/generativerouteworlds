using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Popmem.Domain
{
    public sealed class ContractException : Exception
    {
        public readonly string Code;
        public ContractException(string code, string message) : base(code + ": " + message) { Code=code; }
    }
    public static class Guard
    {
        public static void Require(bool ok, string code, string message) { if (!ok) throw new ContractException(code,message); }
        public static double Finite(double value, string name)
        { Require(!double.IsNaN(value) && !double.IsInfinity(value),"nonfinite",name); return value; }
        public static double Range(double value, double min, double max, string name)
        { Finite(value,name); Require(value>=min && value<=max,"range",name); return value; }
        public static void Id(string value, string name)
        { Require(value!=null && Regex.IsMatch(value,@"^[A-Za-z0-9][A-Za-z0-9._-]{0,127}\z") && !value.Contains(".."),"invalid-id",name); }
        public static void Hash(string value, string name)
        { Require(value!=null && Regex.IsMatch(value,@"^[a-f0-9]{64}\z"),"invalid-hash",name); }
        public static void Version(int schema, string type) { Require(schema==1,"unsupported-schema",type+" needs schema 1; original data preserved"); }
        public static void Pose(PoseRecord pose)
        { Require(pose!=null,"missing-pose","pose"); Finite(pose.x_m,"x_m"); Finite(pose.y_m,"y_m"); Finite(pose.z_m,"z_m"); Finite(pose.yaw_deg,"yaw_deg"); }
        public static void Reference(ManifestRef reference, string kind)
        { Require(reference!=null,"missing-reference",kind); Id(reference.id,"reference.id"); Hash(reference.sha256,"reference.sha256"); Require(reference.kind==kind,"reference-kind",kind); }
        public static void Unique(IEnumerable<string> values, string name)
        { var set=new HashSet<string>(StringComparer.Ordinal); foreach(var value in values) { Id(value,name); Require(set.Add(value),"duplicate-id",name+":"+value); } }
        public static void EnumValue<T>(T value, string name) where T:struct
        { Require(Enum.IsDefined(typeof(T),value),"invalid-enum",name); }
    }
}
