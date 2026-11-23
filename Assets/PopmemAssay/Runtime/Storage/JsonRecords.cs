using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Popmem.Domain;

namespace Popmem.Application
{
    // JSON.NET is the serializer. This thin canonical writer defines ONLY the hash encoding.
    // All object keys are ordinal-sorted; arrays preserve order; finite doubles use invariant G17.
    public static class JsonRecords
    {
        static JsonSerializerSettings Settings()
        {
            return new JsonSerializerSettings { TypeNameHandling=TypeNameHandling.None,MetadataPropertyHandling=MetadataPropertyHandling.Ignore,
                MissingMemberHandling=MissingMemberHandling.Error,DateParseHandling=DateParseHandling.None,
                FloatParseHandling=FloatParseHandling.Double,Culture=CultureInfo.InvariantCulture,MaxDepth=64,CheckAdditionalContent=true };
        }
        public static string Write<T>(T value)
        {
            Guard.Require(value!=null,"null-record","cannot serialize null root");
            JToken token=JToken.FromObject(value,JsonSerializer.Create(Settings()));
            using(var output=new StringWriter(CultureInfo.InvariantCulture))
            using(var writer=new JsonTextWriter(output) { Formatting=Formatting.None,Culture=CultureInfo.InvariantCulture,StringEscapeHandling=StringEscapeHandling.EscapeNonAscii })
            { Canonical(token,writer); writer.Flush(); return output.ToString(); }
        }
        public static T Read<T>(string json)
        {
            Guard.Require(json!=null&&json.Length<=16*1024*1024,"record-size","null or >16 MiB record");
            try {
                JToken token;
                using(var input=new StringReader(json))
                using(var reader=new JsonTextReader(input) { DateParseHandling=DateParseHandling.None,FloatParseHandling=FloatParseHandling.Double,MaxDepth=64 })
                {
                    token=JToken.Load(reader,new JsonLoadSettings { DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error });
                    Guard.Require(!reader.Read(),"trailing-json","extra JSON content");
                }
                Guard.Require(token.Type!=JTokenType.Null,"null-record","null root is not a record");
                RequireFields(token,typeof(T)); // Absent fields cannot quietly acquire constructor defaults.
                ValidateFinite(token);
                return token.ToObject<T>(JsonSerializer.Create(Settings()));
            }
            catch(JsonException) { throw new ContractException("invalid-json","invalid, duplicate or unknown JSON fields; original file preserved"); }
        }
        public static T Copy<T>(T value) { return Read<T>(Write(value)); }
        public static string Hash<T>(T value) { return HashText(Write(value)); }
        public static string HashText(string value) { return SeedDerivation.Sha256(new UTF8Encoding(false,true).GetBytes(value)); }
        static void RequireFields(JToken token,Type type)
        {
            if(token.Type==JTokenType.Null) return; // Nullability/required references are checked by semantic validators.
            if(type.IsArray) { Guard.Require(token is JArray,"record-shape",type.Name+" must be an array"); foreach(var child in (JArray)token) RequireFields(child,type.GetElementType()); return; }
            if(type.IsGenericType&&typeof(IList).IsAssignableFrom(type)) { Guard.Require(token is JArray,"record-shape",type.Name+" must be an array"); foreach(var child in (JArray)token) RequireFields(child,type.GetGenericArguments()[0]); return; }
            if(type.IsPrimitive||type.IsEnum||type==typeof(string)||type==typeof(decimal)) return;
            var obj=token as JObject; Guard.Require(obj!=null,"record-shape",type.Name+" must be an object");
            foreach(var field in type.GetFields(BindingFlags.Instance|BindingFlags.Public))
            {
                JToken child; Guard.Require(obj.TryGetValue(field.Name,StringComparison.Ordinal,out child),"missing-field",type.Name+"."+field.Name);
                RequireFields(child,field.FieldType);
            }
        }
        static void ValidateFinite(JToken token)
        {
            if(token.Type==JTokenType.Float) Guard.Finite(token.Value<double>(),"JSON numeric field");
            foreach(var child in token.Children()) ValidateFinite(child);
        }
        static void Canonical(JToken token,JsonTextWriter writer)
        {
            switch(token.Type) {
                case JTokenType.Object:
                    writer.WriteStartObject();
                    foreach(var p in ((JObject)token).Properties().OrderBy(p=>p.Name,StringComparer.Ordinal)) { writer.WritePropertyName(p.Name); Canonical(p.Value,writer); }
                    writer.WriteEndObject(); break;
                case JTokenType.Array:
                    writer.WriteStartArray(); foreach(var x in (JArray)token) Canonical(x,writer); writer.WriteEndArray(); break;
                case JTokenType.Float:
                    double d=token.Value<double>(); Guard.Finite(d,"canonical number");
                    writer.WriteRawValue(d==0?"0":d.ToString("G17",CultureInfo.InvariantCulture).Replace('E','e')); break;
                case JTokenType.Integer: writer.WriteRawValue(Convert.ToString(((JValue)token).Value,CultureInfo.InvariantCulture)); break;
                case JTokenType.String: writer.WriteValue(token.Value<string>()); break;
                case JTokenType.Boolean: writer.WriteValue(token.Value<bool>()); break;
                case JTokenType.Null: writer.WriteNull(); break;
                default: throw new ContractException("canonical-type","unsupported JSON token "+token.Type);
            }
        }
    }
}
