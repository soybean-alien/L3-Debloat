// L3 Debloat by soybean_alien
// GPL-3.0 License
namespace L3Debloat;

/// <summary>
/// Writes the tinyuz format (github.com/sisong/tinyuz, MIT) for the one case needed here: a single colour
/// repeated over every LED, which is three literal bytes followed by one long match three bytes back.
/// </summary>
public static class Tinyuz
{
    public static byte[] SolidColor(Color color, int leds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(leds, 2);
        var w = new Writer();
        w.Literal(color.R);
        w.Literal(color.G);
        w.Literal(color.B);
        w.Match(length: (leds - 1) * 3, distance: 3);
        w.End();
        return w.Bytes.ToArray();
    }

    sealed class Writer
    {
        public readonly List<byte> Bytes = [3, 0, 0, 0]; // dictionary size, little-endian
        int _typeIndex, _typeBits;

        // Type bits are packed low bit first into bytes that sit between the data bytes.
        void Bit(int bit)
        {
            if (_typeBits == 0)
            {
                _typeIndex = Bytes.Count;
                Bytes.Add(0);
            }
            Bytes[_typeIndex] |= (byte)(bit << _typeBits);
            _typeBits = (_typeBits + 1) % 8;
        }

        void Length(int value)
        {
            int count = 1;
            while (value >= 1 << count) value -= 1 << count++;
            while (count-- > 0)
            {
                Bit((value >> count) & 1);
                Bit(count > 0 ? 1 : 0);
            }
        }

        public void Literal(byte value)
        {
            Bit(1);
            Bytes.Add(value);
        }

        public void Match(int length, byte distance)
        {
            Bit(0);
            Length(length - 2);
            Bit(0); // after literals: "not the same distance as last time"
            Bytes.Add(distance);
        }

        public void End()
        {
            Bit(0);
            Length(3); // control code 3 = end of stream
            Bytes.Add(0);
        }
    }
}
