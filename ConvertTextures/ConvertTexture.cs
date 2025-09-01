using System.Drawing;
using System.IO;
using System.Text;

namespace ConvertTextures
{
    internal class ConvertTexture
    {
        static readonly Color[] _originalColors = {
            Color.FromArgb(0, 0, 0, 0),
            Color.FromArgb(255, 0, 0),
            Color.FromArgb(0, 255, 0),
            Color.FromArgb(0, 0, 255)
        };

        static readonly Color[] _colorsB = {
            Color.FromArgb(0, 0, 0, 0),
            Color.FromArgb(72, 72, 72),
            Color.FromArgb(36, 36, 36),
            Color.FromArgb(0, 0, 0)
        };
        
        static readonly Color[] _colorsW = {
            Color.FromArgb(0, 0, 0, 0),
            Color.FromArgb(255, 255, 255),
            Color.FromArgb(219, 219, 219),
            Color.FromArgb(72, 72, 72)
        };


        static readonly char[] charMap = { '.', '*', '#', ' ' };

        static readonly Dictionary<string, string> _textures = new Dictionary<string, string>();
        
        public static void ConvertTextureMain()
        {
            var path = Path.Combine(Environment.CurrentDirectory,"TextureSet");
            var files = Directory.EnumerateFiles(path).Where(s => s.EndsWith(".png"));

            var wdir = Path.Combine(path, "w");
            var bdir = Path.Combine(path, "b");
            var tdir = Path.Combine(path, "t");
            
            if(Directory.Exists(wdir))
                Directory.Delete(wdir, true);
                
            if(Directory.Exists(bdir))
                Directory.Delete(bdir, true);    
            
            if(Directory.Exists(tdir))
                Directory.Delete(tdir, true);

            Directory.CreateDirectory(wdir);
            Directory.CreateDirectory(bdir);
            Directory.CreateDirectory(tdir);
            
            Parallel.ForEach(files, (imagePath) =>
            {
                string result = ConvertImageToPackedString(imagePath);
                var name = Path.GetFileNameWithoutExtension(imagePath);
                DecodeStringToImage(result, Path.Combine(wdir, name+".png"), _colorsW);
                DecodeStringToImage(result, Path.Combine(bdir, name+".png"), _colorsB);
                _textures[name] = result;

                File.WriteAllText(Path.Combine(tdir, name+".txt"), result);
                string textRepresentation = DecodeStringToCharGrid(result, charMap);
                Console.WriteLine(textRepresentation);
            });


            const double SPACING = 255.0 / 7.0;

            var sb = new StringBuilder();
            for (var index = 1; index < _colorsW.Length; index++)
            {
                var color = _colorsW[index];
                sb.Append((char)(0xe100 + ((int)Math.Round(color.R / SPACING) << 6) + ((int)Math.Round(color.G / SPACING) << 3) + (int)Math.Round(color.B / SPACING)));
            }
            
            for (var index = 1; index < _colorsB.Length; index++)
            {
                var color = _colorsB[index];
                sb.Append((char)(0xe100 + ((int)Math.Round(color.R / SPACING) << 6) + ((int)Math.Round(color.G / SPACING) << 3) + (int)Math.Round(color.B / SPACING)));
            }

            sb.Append(_textures["p"]);
            sb.Append(_textures["r"]);
            sb.Append(_textures["n"]);
            sb.Append(_textures["b"]);
            sb.Append(_textures["q"]);
            sb.Append(_textures["k"]);
            
            File.WriteAllText(Path.Combine(path, "atlas.txt"), sb.ToString());
        }

        static string ConvertImageToPackedString(string imagePath)
        {
            using (Bitmap bitmap = new Bitmap(imagePath))
            {
                if (bitmap.Width > 127 || bitmap.Height > 127)
                    throw new ArgumentException("Image dimensions must be <= 127x127 (7 bits each).");

                StringBuilder sb = new StringBuilder();

                // First char: ignored bit + width (7 bits) + height (7 bits) + ignored last bit
                int headerBits = (bitmap.Width << 8) | (bitmap.Height << 1);
                char headerChar = (char)headerBits;
                sb.Append(headerChar);

                // Process pixels: each char = 1 ignored bit + 14 bits (7 pixels * 2 bits each) + 1 ignored bit
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x += 7)
                    {
                        int colorBits = 0;
                        for (int i = 0; i < 7; i++)
                        {
                            colorBits <<= 2; // 2 bits per pixel
                            if (x + i < bitmap.Width)
                            {
                                Color pixelColor = bitmap.GetPixel(x + i, y);
                                int colorIndex = GetColorIndex(pixelColor);
                                colorBits |= colorIndex;
                            }
                        }

                        // Shift left 1 (ignored first bit), then append 0 for ignored last bit → still fits in 16 bits
                        int packedBits = colorBits << 1;
                        
                        if (packedBits < 32)
                        {
                            packedBits |= 0x8000;
                        }

                        char packedChar = (char)packedBits;
                        sb.Append(packedChar);
                    }
                }

                return sb.ToString();
            }
        }
        
        static void DecodeStringToImage(string packed, string outputPath, Color[] colors)
        {
            if (string.IsNullOrEmpty(packed))
                throw new ArgumentException("Packed string is empty.");

            // Read header
            char headerChar = packed[0];
            int headerBits = headerChar;
            int width = (headerBits >> 8) & 0x7F;  // extract width
            int height = (headerBits >> 1) & 0x7F; // extract height

            using (Bitmap bitmap = new Bitmap(width, height))
            {
                int index = 1; // Start after header

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x += 7)
                    {
                        if (index >= packed.Length)
                            throw new ArgumentException("Packed string is too short for expected pixels.");

                        int bits = packed[index++];
                        bits >>= 1; // remove ignored first bit

                        for (int i = 6; i >= 0; i--) // extract 7 pixels
                        {
                            if (x + (6 - i) < width)
                            {
                                int colorIndex = (bits >> (i * 2)) & 0b11; // 2 bits per pixel
                                bitmap.SetPixel(x + (6 - i), y, colors[colorIndex]);
                            }
                        }
                    }
                }

                bitmap.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        
        static string DecodeStringToCharGrid(string packed, char[] charMap)
        {
            if (string.IsNullOrEmpty(packed))
                throw new ArgumentException("Packed string is empty.");

            if (charMap.Length != 4)
                throw new ArgumentException("charMap must have exactly 4 characters (for 4 colors).");

            // Read header
            char headerChar = packed[0];
            int headerBits = headerChar;
            int width = (headerBits >> 8) & 0x7F;  // extract width (7 bits)
            int height = (headerBits >> 1) & 0x7F; // extract height (7 bits)

            StringBuilder sb = new StringBuilder(width * height + height);

            int index = 1; // Start after header
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x += 7)
                {
                    if (index >= packed.Length)
                        throw new ArgumentException("Packed string is too short for expected pixels.");

                    int bits = packed[index++];
                    bits >>= 1; // remove ignored first bit

                    for (int i = 6; i >= 0; i--) // 7 pixels
                    {
                        int pos = x + (6 - i);
                        if (pos < width)
                        {
                            int colorIndex = (bits >> (i * 2)) & 0b11; // 2 bits per pixel
                            sb.Append(charMap[colorIndex]);
                        }
                    }
                }
                sb.AppendLine(); // new line after each row
            }

            return sb.ToString();
        }

        static int GetColorIndex(Color color)
        {
            for (int i = 0; i < _originalColors.Length; i++)
            {
                if (color.ToArgb() == _originalColors[i].ToArgb())
                    return i;
            }
            throw new ArgumentException("Color not recognized.");
        }
    }
}
