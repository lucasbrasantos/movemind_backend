using System.Buffers.Binary;

namespace MoveMind.Util.Helpers
{
    public readonly record struct ResultadoValidacaoImagemRefeicao(string? ContentType, uint Largura, uint Altura, bool ExcedeLimiteDimensoes);

    public static class ValidacaoImagemRefeicao
    {
        public const int LimitePixelsPadrao = 32000000;

        public static string? ContentType(byte[] bytes, int maximoPixels = LimitePixelsPadrao) => Validar(bytes, maximoPixels).ContentType;

        public static ResultadoValidacaoImagemRefeicao Validar(byte[] bytes, int maximoPixels = LimitePixelsPadrao)
        {
            uint largura = 0, altura = 0;
            var excedeLimite = false;
            var limite = Math.Clamp(maximoPixels, 1, 100000000);
            var mime = DetectarContentType(bytes, (w, h) =>
            {
                largura = w; altura = h;
                excedeLimite = w > 10000 || h > 10000 || (ulong)w * h > (ulong)limite;
                return w > 0 && h > 0 && !excedeLimite;
            });
            return new(mime, largura, altura, excedeLimite);
        }

        private static string? DetectarContentType(byte[] bytes, Func<uint, uint, bool> validarDimensoes)
        {
            var s = bytes.AsSpan();
            if (s.Length >= 33 && s[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            {
                var pos = 8; var cabecalho = false; var dados = false;
                while (pos <= s.Length - 12)
                {
                    var length = BinaryPrimitives.ReadUInt32BigEndian(s[pos..]);
                    if (length > s.Length - pos - 12) return null;
                    var len = (int)length;
                    var tipo = s.Slice(pos + 4, 4);
                    var crc = Crc(s.Slice(pos + 4, len + 4));
                    if (crc != BinaryPrimitives.ReadUInt32BigEndian(s[(pos + 8 + len)..])) return null;
                    if (!cabecalho)
                    {
                        if (!tipo.SequenceEqual("IHDR"u8) || len != 13
                            || !validarDimensoes(BinaryPrimitives.ReadUInt32BigEndian(s[(pos + 8)..]), BinaryPrimitives.ReadUInt32BigEndian(s[(pos + 12)..]))) return null;
                        cabecalho = true;
                    }
                    if (tipo.SequenceEqual("IDAT"u8) && len > 0) dados = true;
                    if (tipo.SequenceEqual("IEND"u8)) return dados && len == 0 && pos + 12 == s.Length ? "image/png" : null;
                    pos += len + 12;
                }
                return null;
            }
            if (s.Length >= 12 && s[0] == 255 && s[1] == 216 && s[^2] == 255 && s[^1] == 217)
            {
                var pos = 2; var dimensoes = false;
                while (pos < s.Length - 2)
                {
                    if (s[pos++] != 255) return null;
                    while (pos < s.Length && s[pos] == 255) pos++;
                    if (pos >= s.Length) return null;
                    var marker = s[pos++];
                    if (marker is 0 or 216 or 217) return null;
                    if (pos > s.Length - 2) return null;
                    var len = BinaryPrimitives.ReadUInt16BigEndian(s[pos..]);
                    if (len < 2 || pos + len > s.Length - 2) return null;
                    if (marker is 192 or 193 or 194)
                    {
                        if (len < 8 || !validarDimensoes(BinaryPrimitives.ReadUInt16BigEndian(s[(pos + 5)..]), BinaryPrimitives.ReadUInt16BigEndian(s[(pos + 3)..]))) return null;
                        dimensoes = true;
                    }
                    if (marker == 218) return dimensoes && pos + len < s.Length - 2 ? "image/jpeg" : null;
                    pos += len;
                }
            }
            if (s.Length >= 20 && s[..4].SequenceEqual("RIFF"u8) && s.Slice(8, 4).SequenceEqual("WEBP"u8)
                && BinaryPrimitives.ReadUInt32LittleEndian(s[4..]) == s.Length - 8)
            {
                var pos = 12; var imagem = false;
                while (pos <= s.Length - 8)
                {
                    var len = BinaryPrimitives.ReadUInt32LittleEndian(s[(pos + 4)..]);
                    if (len > s.Length - pos - 8) return null;
                    var chunk = s.Slice(pos, 4);
                    if (chunk.SequenceEqual("VP8 "u8))
                    {
                        if (len < 10 || !s.Slice(pos + 11, 3).SequenceEqual(new byte[] { 157, 1, 42 })
                            || !validarDimensoes((uint)(BinaryPrimitives.ReadUInt16LittleEndian(s[(pos + 14)..]) & 0x3fff),
                                (uint)(BinaryPrimitives.ReadUInt16LittleEndian(s[(pos + 16)..]) & 0x3fff))) return null;
                        imagem = true;
                    }
                    if (chunk.SequenceEqual("VP8L"u8))
                    {
                        if (len < 5 || s[pos + 8] != 47) return null;
                        var bits = BinaryPrimitives.ReadUInt32LittleEndian(s[(pos + 9)..]);
                        if (!validarDimensoes((bits & 0x3fff) + 1, ((bits >> 14) & 0x3fff) + 1)) return null;
                        imagem = true;
                    }
                    pos += 8 + (int)len + (int)(len % 2);
                }
                return imagem && pos == s.Length ? "image/webp" : null;
            }
            return null;
        }

        private static uint Crc(ReadOnlySpan<byte> bytes)
        {
            var crc = uint.MaxValue;
            foreach (var b in bytes)
            {
                crc ^= b;
                for (var i = 0; i < 8; i++) crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xedb88320u : 0);
            }
            return ~crc;
        }
    }
}
