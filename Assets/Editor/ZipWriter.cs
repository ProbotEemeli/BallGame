using System.IO;
using System.Text;

// Yksinkertainen zip-tiedoston kirjoittaja. Tiedostoja ei pakata uudelleen,
// koska Unity on jo pakannut selainversion tiedostot.
public static class ZipWriter
{
    private const ushort Version = 20;
    private const ushort Utf8Names = 0x0800;
    private const ushort DosDate = 0x5C21; // 1.1.2026, päiväyksellä ei ole pelille merkitystä

    // Pakkaa kansion sisällön niin, että index.html on zipin juuressa
    public static void Create(string folder, string zipPath)
    {
        string root = Path.GetFullPath(folder);
        MemoryStream directory = new MemoryStream();
        ushort count = 0;

        using (BinaryWriter zip = new BinaryWriter(new FileStream(zipPath, FileMode.Create)))
        using (BinaryWriter list = new BinaryWriter(directory))
        {
            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                // Zipin sisällä polut kirjoitetaan aina /-merkillä
                string entryName = file.Substring(root.Length + 1).Replace('\\', '/');
                byte[] name = Encoding.UTF8.GetBytes(entryName);
                byte[] data = File.ReadAllBytes(file);
                uint crc = Crc32(data);
                uint offset = (uint)zip.BaseStream.Position;

                zip.Write(0x04034b50u);
                WriteCommon(zip, crc, data.Length, name.Length);
                zip.Write(name);
                zip.Write(data);

                list.Write(0x02014b50u);
                list.Write(Version);
                WriteCommon(list, crc, data.Length, name.Length);
                list.Write((ushort)0); // Kommentin pituus
                list.Write((ushort)0); // Levyn numero
                list.Write((ushort)0); // Sisäiset määreet
                list.Write(0u);        // Ulkoiset määreet
                list.Write(offset);
                list.Write(name);
                count++;
            }

            list.Flush();
            uint listStart = (uint)zip.BaseStream.Position;
            zip.Write(directory.ToArray());

            zip.Write(0x06054b50u);
            zip.Write((ushort)0);
            zip.Write((ushort)0);
            zip.Write(count);
            zip.Write(count);
            zip.Write((uint)directory.Length);
            zip.Write(listStart);
            zip.Write((ushort)0);
        }
    }

    // Kentät, jotka ovat samat tiedoston otsikossa ja hakemistossa
    private static void WriteCommon(BinaryWriter writer, uint crc, int size, int nameLength)
    {
        writer.Write(Version);
        writer.Write(Utf8Names);
        writer.Write((ushort)0); // Ei pakkausta
        writer.Write((ushort)0); // Kellonaika
        writer.Write(DosDate);
        writer.Write(crc);
        writer.Write((uint)size);
        writer.Write((uint)size);
        writer.Write((ushort)nameLength);
        writer.Write((ushort)0); // Lisäkentän pituus
    }

    private static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte value in data)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1u) != 0u ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }
        return ~crc;
    }
}
