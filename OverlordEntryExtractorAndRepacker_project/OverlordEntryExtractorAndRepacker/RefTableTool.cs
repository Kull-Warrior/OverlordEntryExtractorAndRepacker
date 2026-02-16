using System.IO;

namespace OverlordEntryExtractorAndRepacker
{
    public class RefTableTool
    {
        const int HEADER_SIZE = 176;

        class EntryData
        {
            public uint Id;
            public byte[] Data = Array.Empty<byte>();
        }

        // ================= EXPLODE =================

        public static void ExplodeFile(string path)
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);

            string outDir = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path));
            Directory.CreateDirectory(outDir);

            File.WriteAllBytes(Path.Combine(outDir, "header.bin"), br.ReadBytes(HEADER_SIZE));
            ExplodeRefTable(br, outDir, false, 0);
        }

        static void ExplodeRefTable(BinaryReader br, string outDir, bool nested1A = false, int depth = 0)
        {
            long fileEnd = br.BaseStream.Length;

            if (nested1A) br.ReadBytes(3); // 01 01 00
            byte type = br.ReadByte();
            int count8 = type < 128 ? type : type - 128;
            uint count32 = type >= 128 ? br.ReadUInt32() : 0u;

            var entries = new List<(uint id, uint off)>();

            for (int i = 0; i < count8; i++)
                entries.Add((br.ReadByte(), br.ReadByte()));

            for (int i = 0; i < count32; i++)
                entries.Add((br.ReadUInt32(), br.ReadUInt32()));

            long dataStart = br.BaseStream.Position;

            var resolved = entries
                .Select(e => (e.id, start: dataStart + e.off))
                .OrderBy(e => e.start)
                .ToList();

            for (int i = 0; i < resolved.Count; i++)
            {
                long end = i == resolved.Count - 1 ? fileEnd : resolved[i + 1].start;
                br.BaseStream.Position = resolved[i].start;
                var data = br.ReadBytes((int)(end - resolved[i].start));

                string name = $"{resolved[i].id:X4}.bin";
                string path = Path.Combine(outDir, name);

                if ((resolved[i].id == 0x1A) && depth == 0)
                {
                    string sub = Path.Combine(outDir, $"{resolved[i].id:X4}");
                    Directory.CreateDirectory(sub);
                    using var ms = new MemoryStream(data);
                    using var subBr = new BinaryReader(ms);
                    ExplodeRefTable(subBr, sub, true, depth + 1);
                }
                else
                {
                    File.WriteAllBytes(path, data);
                }
            }
        }

        // ================= REBUILD =================

        public static void Rebuild(string dir)
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            bw.Write(File.ReadAllBytes(Path.Combine(dir, "header.bin")));
            bw.Write(BuildRefTable(dir, 0));

            // Create rebuild file one directory up using folder name
            DirectoryInfo dirInfo = new DirectoryInfo(dir);
            string parentDir = dirInfo.Parent.FullName;
            string rebuildFileName = dirInfo.Name + "_rebuilt";

            File.WriteAllBytes(parentDir + "\\" + rebuildFileName, ms.ToArray());
        }

        static byte[] BuildRefTable(string dir, int depth)
        {
            var entries = new List<EntryData>();
            foreach (var item in Directory.GetFileSystemEntries(dir).Where(f => Path.GetFileName(f) != "header.bin").OrderBy(f => f))
            {
                if (Directory.Exists(item) && depth == 0) // only top-level 1A directories
                {
                    uint id = 0x1A;
                    var childData = BuildRefTable(item, depth + 1);
                    using var ms = new MemoryStream();
                    using var bw = new BinaryWriter(ms);
                    bw.Write([0x01, 0x01, 0x00]); // 1A prefix
                    bw.Write(childData);
                    entries.Add(new EntryData { Id = id, Data = ms.ToArray() });
                }
                else if (File.Exists(item) && Path.GetExtension(item) == ".bin")
                {
                    string name = Path.GetFileNameWithoutExtension(item);
                    uint id = Convert.ToUInt32(name, 16); // preserve full ID (big or small)
                    entries.Add(new EntryData { Id = id, Data = File.ReadAllBytes(item) });
                }
            }

            // Convergent small/big classification
            List<(byte id, uint off)> small;
            List<(uint id, uint off)> big;
            byte type;

            while (true)
            {
                small = new List<(byte id, uint off)>();
                big = new List<(uint id, uint off)>();
                int offset = 0;

                foreach (var e in entries)
                {
                    if (offset > 255)
                        big.Add((e.Id, (uint)offset));
                    else
                        small.Add(((byte)e.Id, (uint)offset));
                    offset += e.Data.Length;
                }

                type = (byte)(small.Count | (big.Count > 0 ? 0x80 : 0));
                if (small.Count + big.Count == entries.Count)
                    break;
            }

            using var msOut = new MemoryStream();
            using var bwOut = new BinaryWriter(msOut);
            {
                bwOut.Write(type);
                if (big.Count > 0) bwOut.Write((uint)big.Count);

                foreach (var s in small)
                {
                    bwOut.Write(s.id);
                    bwOut.Write((byte)s.off);
                }
                foreach (var b in big)
                {
                    bwOut.Write(b.id);
                    bwOut.Write(b.off);
                }
                foreach (var e in entries)
                    bwOut.Write(e.Data);

                return msOut.ToArray();
            }
        }
    }

}
