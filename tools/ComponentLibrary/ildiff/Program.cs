using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;

// usage: ildiff <baseDll> <headDll> <outFile> [extraHeadDll...]
var baseDump = new Dictionary<string, string>();
var headDump = new Dictionary<string, string>();
new Dumper(args[0], baseDump).Run();
new Dumper(args[1], headDump).Run();
foreach (var extra in args.Skip(3)) new Dumper(extra, headDump).Run();

var onlyBase = baseDump.Keys.Except(headDump.Keys).OrderBy(k => k, StringComparer.Ordinal).ToList();
var onlyHead = headDump.Keys.Except(baseDump.Keys).OrderBy(k => k, StringComparer.Ordinal).ToList();
var changed = baseDump.Keys.Intersect(headDump.Keys).Where(k => baseDump[k] != headDump[k]).OrderBy(k => k, StringComparer.Ordinal).ToList();
using (var pw = new StreamWriter(args[2] + ".pairs.txt")) foreach (var k in changed) { var pa = baseDump[k].Split((char)10); var pb = headDump[k].Split((char)10); pw.WriteLine("##### " + k + "  lines " + pa.Length + " / " + pb.Length); if (pa.Length != pb.Length) { pw.WriteLine("  different length"); continue; } foreach (var g in pa.Zip(pb).Where(p => p.First != p.Second).Select(p => (A: System.Text.RegularExpressions.Regex.Replace(p.First, "^[0-9a-f]{4} ", ""), B: System.Text.RegularExpressions.Regex.Replace(p.Second, "^[0-9a-f]{4} ", ""))).Where(p => p.A != p.B).GroupBy(p => p.A.StartsWith("ldc.i4 ") && p.B.StartsWith("ldc.i4 ") ? "int shifted by " + (long.Parse(p.B[7..]) - long.Parse(p.A[7..])) : p.A + "  ==>  " + p.B)) pw.WriteLine("  x" + g.Count() + " " + g.Key); }
using var w = new StreamWriter(args[2]);
w.WriteLine($"members base {baseDump.Count}, head {headDump.Count}, only base {onlyBase.Count}, only head {onlyHead.Count}, changed {changed.Count}");
Console.WriteLine($"members base {baseDump.Count}, head {headDump.Count}, only base {onlyBase.Count}, only head {onlyHead.Count}, changed {changed.Count}");
w.WriteLine("=== ONLY BASE"); foreach (var k in onlyBase) w.WriteLine(k);
w.WriteLine("=== ONLY HEAD"); foreach (var k in onlyHead) w.WriteLine(k);
w.WriteLine("=== CHANGED"); foreach (var k in changed) w.WriteLine(k);
w.WriteLine("=== DETAIL OF CHANGED");
foreach (var k in changed)
{
    w.WriteLine("##### " + k);
    var a = baseDump[k].Split('\n'); var b = headDump[k].Split('\n');
    int i = 0; while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
    int ea = a.Length - 1, eb = b.Length - 1; while (ea >= i && eb >= i && a[ea] == b[eb]) { ea--; eb--; }
    for (var x = i; x <= ea; x++) w.WriteLine("- " + a[x]);
    for (var x = i; x <= eb; x++) w.WriteLine("+ " + b[x]);
}

sealed class Dumper
{
    readonly MetadataReader r; readonly PEReader pe; readonly Dictionary<string, string> sink; readonly string asm; readonly Provider provider;
    static readonly Dictionary<ushort, OpCode> Ops = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)).ToDictionary(o => unchecked((ushort)o.Value));

    public Dumper(string path, Dictionary<string, string> sink)
    {
        pe = new PEReader(new MemoryStream(File.ReadAllBytes(path)));
        r = pe.GetMetadataReader(); this.sink = sink; asm = r.GetString(r.GetAssemblyDefinition().Name);
        provider = new Provider(this);
    }

    public void Run()
    {
        foreach (var h in r.TypeDefinitions)
        {
            var t = r.GetTypeDefinition(h);
            var name = TypeName(h);
            var sb = new StringBuilder();
            sb.Append(t.Attributes).Append('\n').Append("base ").Append(t.BaseType.IsNil ? "" : Tok(t.BaseType)).Append('\n');
            foreach (var i in t.GetInterfaceImplementations()) sb.Append("impl ").Append(Tok(r.GetInterfaceImplementation(i).Interface)).Append('\n');
            foreach (var g in t.GetGenericParameters()) { var gp = r.GetGenericParameter(g); sb.Append("gp ").Append(r.GetString(gp.Name)).Append(gp.Attributes).Append('\n'); }
            Attrs(sb, t.GetCustomAttributes());
            sink[$"T {name}"] = sb.ToString();
            foreach (var fh in t.GetFields())
            {
                var f = r.GetFieldDefinition(fh); var fs = new StringBuilder();
                fs.Append(f.Attributes).Append(' ').Append(f.DecodeSignature(provider, null)).Append('\n');
                var c = f.GetDefaultValue(); if (!c.IsNil) fs.Append("const ").Append(ConstantText(c)).Append('\n');
                if ((f.Attributes & FieldAttributes.HasFieldRVA) != 0) { var size = 0; try { size = SizeOf(f); } catch { } if (size > 0) fs.Append("rva ").Append(Convert.ToHexString(SHA256.HashData(pe.GetSectionData(f.GetRelativeVirtualAddress()).GetContent(0, size).AsSpan()))).Append('\n'); }
                Attrs(fs, f.GetCustomAttributes());
                sink[$"F {name}::{r.GetString(f.Name)}"] = fs.ToString();
            }
            foreach (var mh in t.GetMethods())
            {
                var m = r.GetMethodDefinition(mh); var ms = new StringBuilder(); var sig = m.DecodeSignature(provider, null);
                ms.Append(m.Attributes).Append(' ').Append(m.ImplAttributes).Append(' ').Append(sig.ReturnType).Append('\n');
                foreach (var ph in m.GetParameters()) { var p = r.GetParameter(ph); ms.Append("param ").Append(p.SequenceNumber).Append(' ').Append(r.GetString(p.Name)).Append(' ').Append(p.Attributes); var dv = p.GetDefaultValue(); if (!dv.IsNil) ms.Append(" = ").Append(ConstantText(dv)); ms.Append('\n'); Attrs(ms, p.GetCustomAttributes()); }
                Attrs(ms, m.GetCustomAttributes());
                if (m.RelativeVirtualAddress != 0) Body(ms, m);
                sink[$"M {name}::{r.GetString(m.Name)}({string.Join(",", sig.ParameterTypes)}){(sig.GenericParameterCount > 0 ? "`" + sig.GenericParameterCount : "")}->{sig.ReturnType}"] = ms.ToString();
            }
            foreach (var ph in t.GetProperties())
            {
                var p = r.GetPropertyDefinition(ph); var ps = new StringBuilder(); var sig = p.DecodeSignature(provider, null);
                ps.Append(p.Attributes).Append(' ').Append(sig.ReturnType).Append('\n'); Attrs(ps, p.GetCustomAttributes());
                sink[$"P {name}::{r.GetString(p.Name)}({string.Join(",", sig.ParameterTypes)})"] = ps.ToString();
            }
            foreach (var eh in t.GetEvents()) { var e = r.GetEventDefinition(eh); sink[$"E {name}::{r.GetString(e.Name)}"] = Tok(e.Type); }
        }
        foreach (var rh in r.ManifestResources)
        {
            var res = r.GetManifestResource(rh); if (!res.Implementation.IsNil) continue;
            var dir = pe.PEHeaders.CorHeader.ResourcesDirectory; var reader = pe.GetSectionData(dir.RelativeVirtualAddress).GetReader((int)res.Offset, dir.Size - (int)res.Offset);
            var len = reader.ReadInt32(); sink[$"R {asm} {r.GetString(res.Name)}"] = Convert.ToHexString(SHA256.HashData(reader.ReadBytes(len)));
        }
        var asb = new StringBuilder(); Attrs(asb, r.GetAssemblyDefinition().GetCustomAttributes());
        var n = 0; foreach (var line in asb.ToString().Split('\n').Where(l => l.Length > 0).OrderBy(l => l, StringComparer.Ordinal)) sink[$"A {asm} {line}"] = (n++ * 0).ToString();
        foreach (var arh in r.AssemblyReferences) { var ar = r.GetAssemblyReference(arh); sink[$"X {asm} -> {r.GetString(ar.Name)} {ar.Version}"] = ""; }
    }

    int SizeOf(FieldDefinition f)
    {
        var br = r.GetBlobReader(f.Signature); br.ReadByte(); var code = br.ReadByte();
        switch (code) { case 0x04: case 0x05: return 1; case 0x06: case 0x07: return 2; case 0x08: case 0x09: return 4; case 0x0a: case 0x0b: return 8; case 0x11: var th = br.ReadTypeHandle(); if (th.Kind == HandleKind.TypeDefinition) return r.GetTypeDefinition((TypeDefinitionHandle)th).GetLayout().Size; return 0; }
        return 0;
    }

    string ConstantText(ConstantHandle c) { var k = r.GetConstant(c); return k.TypeCode + ":" + Convert.ToHexString(r.GetBlobBytes(k.Value)); }

    void Attrs(StringBuilder sb, CustomAttributeHandleCollection attrs)
    {
        foreach (var ah in attrs) { var a = r.GetCustomAttribute(ah); var blob = r.GetBlobBytes(a.Value); var text = new string(Encoding.UTF8.GetString(blob).Select(ch => ch < 32 || ch > 0xfffc ? '.' : ch).ToArray()); sb.Append("attr ").Append(Tok(a.Constructor)).Append(' ').Append(Canon(text)).Append('\n'); }
    }

    void Body(StringBuilder sb, MethodDefinition m)
    {
        var body = pe.GetMethodBody(m.RelativeVirtualAddress);
        sb.Append("maxstack ").Append(body.MaxStack).Append(" init ").Append(body.LocalVariablesInitialized).Append('\n');
        if (!body.LocalSignature.IsNil) foreach (var l in r.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(provider, null)) sb.Append("local ").Append(l).Append('\n');
        foreach (var e in body.ExceptionRegions) sb.Append("eh ").Append(e.Kind).Append(' ').Append(e.TryOffset).Append(' ').Append(e.TryLength).Append(' ').Append(e.HandlerOffset).Append(' ').Append(e.HandlerLength).Append(' ').Append(e.CatchType.IsNil ? "" : Tok(e.CatchType)).Append('\n');
        var br = body.GetILReader();
        while (br.RemainingBytes > 0)
        {
            var off = br.Offset; ushort v = br.ReadByte(); if (v == 0xFE) v = (ushort)(0xFE00 | br.ReadByte());
            var op = Ops[v]; sb.Append(off.ToString("x4")).Append(' ').Append(op.Name).Append(' ');
            switch (op.OperandType)
            {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: sb.Append((br.ReadSByte() + br.Offset).ToString("x4")); break;
                case OperandType.InlineBrTarget: sb.Append((br.ReadInt32() + br.Offset).ToString("x4")); break;
                case OperandType.ShortInlineI: sb.Append(br.ReadSByte()); break;
                case OperandType.ShortInlineVar: sb.Append(br.ReadByte()); break;
                case OperandType.InlineVar: sb.Append(br.ReadUInt16()); break;
                case OperandType.InlineI: sb.Append(br.ReadInt32()); break;
                case OperandType.InlineI8: sb.Append(br.ReadInt64()); break;
                case OperandType.ShortInlineR: sb.Append(br.ReadSingle().ToString("R")); break;
                case OperandType.InlineR: sb.Append(br.ReadDouble().ToString("R")); break;
                case OperandType.InlineString: sb.Append('"').Append(Esc(r.GetUserString(MetadataTokens.UserStringHandle(br.ReadInt32() & 0xFFFFFF)))).Append('"'); break;
                case OperandType.InlineSwitch: var n = br.ReadInt32(); var ts = Enumerable.Range(0, n).Select(_ => br.ReadInt32()).ToArray(); sb.Append(string.Join(",", ts.Select(t => (t + br.Offset).ToString("x4")))); break;
                default: sb.Append(Tok(MetadataTokens.EntityHandle(br.ReadInt32()))); break;
            }
            sb.Append('\n');
        }
    }

    static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r");

    public string Tok(EntityHandle h)
    {
        switch (h.Kind)
        {
            case HandleKind.TypeDefinition: return TypeName((TypeDefinitionHandle)h);
            case HandleKind.TypeReference: return TypeRefName((TypeReferenceHandle)h);
            case HandleKind.TypeSpecification: return r.GetTypeSpecification((TypeSpecificationHandle)h).DecodeSignature(provider, null);
            case HandleKind.MethodDefinition: { var m = r.GetMethodDefinition((MethodDefinitionHandle)h); return Meth(TypeName(m.GetDeclaringType()), r.GetString(m.Name), m.DecodeSignature(provider, null)); }
            case HandleKind.FieldDefinition: { var f = r.GetFieldDefinition((FieldDefinitionHandle)h); return $"{TypeName(f.GetDeclaringType())}::{r.GetString(f.Name)}:{f.DecodeSignature(provider, null)}"; }
            case HandleKind.MemberReference: { var m = r.GetMemberReference((MemberReferenceHandle)h); var p = Tok(m.Parent); return m.GetKind() == MemberReferenceKind.Method ? Meth(p, r.GetString(m.Name), m.DecodeMethodSignature(provider, null)) : $"{p}::{r.GetString(m.Name)}:{m.DecodeFieldSignature(provider, null)}"; }
            case HandleKind.MethodSpecification: { var s = r.GetMethodSpecification((MethodSpecificationHandle)h); return Tok(s.Method) + "<" + string.Join(",", s.DecodeSignature(provider, null)) + ">"; }
            case HandleKind.StandaloneSignature: return "sig";
            default: return h.Kind.ToString();
        }
    }

    static string Meth(string type, string name, MethodSignature<string> s) => $"{type}::{name}({string.Join(",", s.ParameterTypes)})->{s.ReturnType}";

    public string TypeName(TypeDefinitionHandle h)
    {
        var t = r.GetTypeDefinition(h); var n = r.GetString(t.Name); var d = t.GetDeclaringType();
        if (!d.IsNil) return TypeName(d) + "/" + n; var ns = r.GetString(t.Namespace);
        return Canon(ns.Length == 0 ? n : ns + "." + n);
    }

    public string TypeRefName(TypeReferenceHandle h)
    {
        var t = r.GetTypeReference(h); var n = r.GetString(t.Name);
        if (t.ResolutionScope.Kind == HandleKind.TypeReference) return TypeRefName((TypeReferenceHandle)t.ResolutionScope) + "/" + n;
        var ns = r.GetString(t.Namespace); return Canon(ns.Length == 0 ? n : ns + "." + n);
    }

    static readonly string[] Moved = { "ThemeScales", "RarityBand", "MixPalette", "RarityRamp" };
    static string Canon(string s)
    {
        foreach (var m in Moved) s = s.Replace("ScoreTracker.Web.Services.Theming." + m, "MOVED." + m).Replace("ScoreTracker.Components.Theming." + m, "MOVED." + m);
        return s;
    }

    sealed class Provider(Dumper d) : ISignatureTypeProvider<string, object>
    {
        public string GetArrayType(string e, ArrayShape s) => $"{e}[{s.Rank}]";
        public string GetByReferenceType(string e) => e + "&";
        public string GetFunctionPointerType(MethodSignature<string> s) => "fnptr";
        public string GetGenericInstantiation(string g, ImmutableArray<string> a) => $"{g}<{string.Join(",", a)}>";
        public string GetGenericMethodParameter(object c, int i) => "!!" + i;
        public string GetGenericTypeParameter(object c, int i) => "!" + i;
        public string GetModifiedType(string m, string u, bool req) => $"{u} mod({m})";
        public string GetPinnedType(string e) => e + " pinned";
        public string GetPointerType(string e) => e + "*";
        public string GetPrimitiveType(PrimitiveTypeCode t) => t.ToString();
        public string GetSZArrayType(string e) => e + "[]";
        public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => d.TypeName(h);
        public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => d.TypeRefName(h);
        public string GetTypeFromSpecification(MetadataReader r, object c, TypeSpecificationHandle h, byte k) => r.GetTypeSpecification(h).DecodeSignature(this, c);
    }
}
