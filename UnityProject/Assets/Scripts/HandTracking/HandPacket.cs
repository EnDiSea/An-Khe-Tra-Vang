using System;
using System.Buffers.Text;
using UnityEngine;

namespace AnKhe
{
    public struct HandPacket
    {
        public const int JointCount = 21;
        public bool Hand;
        public bool Flap;
        public Vector2 IndexTip;
        public Vector2 MiddleTip;

        private static readonly string[] Keys = { "hand", "flap", "ix", "iy", "mx", "my", "pts" };

        public static bool TryRead(ReadOnlySpan<byte> bytes, Vector2[] points, out HandPacket packet)
        {
            packet = default;
            var reader = new PacketReader(bytes);
            if (!reader.Take('{')) return false;
            int fields = 0;
            int pointCount = 0;
            do
            {
                int field = reader.Field();
                if (field < 0 || (fields & (1 << field)) != 0 || !reader.Take(':')) return false;
                fields |= 1 << field;
                switch (field)
                {
                    case 0: if (!reader.Flag(out packet.Hand)) return false; break;
                    case 1: if (!reader.Flag(out packet.Flap)) return false; break;
                    case 2: if (!reader.Number(out packet.IndexTip.x)) return false; break;
                    case 3: if (!reader.Number(out packet.IndexTip.y)) return false; break;
                    case 4: if (!reader.Number(out packet.MiddleTip.x)) return false; break;
                    case 5: if (!reader.Number(out packet.MiddleTip.y)) return false; break;
                    case 6: if (!reader.Points(points, out pointCount)) return false; break;
                }
            } while (reader.Take(','));

            return fields == 0b1111111 && reader.Take('}') && reader.Empty
                && pointCount == (packet.Hand ? JointCount : 0) && (packet.Hand || !packet.Flap);
        }

        private ref struct PacketReader
        {
            private ReadOnlySpan<byte> remaining;

            public PacketReader(ReadOnlySpan<byte> bytes) => remaining = bytes;

            public bool Empty
            {
                get { SkipWhite(); return remaining.IsEmpty; }
            }

            private void SkipWhite()
            {
                while (!remaining.IsEmpty && remaining[0] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
                    remaining = remaining.Slice(1);
            }

            public bool Take(char token)
            {
                SkipWhite();
                if (remaining.IsEmpty || remaining[0] != (byte)token) return false;
                remaining = remaining.Slice(1);
                return true;
            }

            public int Field()
            {
                if (!Take('"')) return -1;
                int quote = remaining.IndexOf((byte)'"');
                if (quote < 0) return -1;
                ReadOnlySpan<byte> key = remaining.Slice(0, quote);
                remaining = remaining.Slice(quote + 1);
                for (int i = 0; i < Keys.Length; i++)
                    if (Matches(key, Keys[i])) return i;
                return -1;
            }

            private static bool Matches(ReadOnlySpan<byte> bytes, string key)
            {
                if (bytes.Length != key.Length) return false;
                for (int i = 0; i < key.Length; i++)
                    if (bytes[i] != (byte)key[i]) return false;
                return true;
            }

            public bool Flag(out bool value)
            {
                value = Take('1');
                return value || Take('0');
            }

            public bool Number(out float value)
            {
                SkipWhite();
                if (!Utf8Parser.TryParse(remaining, out value, out int consumed)
                    || float.IsNaN(value) || float.IsInfinity(value)) return false;
                remaining = remaining.Slice(consumed);
                return true;
            }

            public bool Points(Vector2[] points, out int count)
            {
                count = 0;
                if (!Take('[')) return false;
                if (Take(']')) return true;
                do
                {
                    if (count >= JointCount || !Take('[') || !Number(out float x) || !Take(',')
                        || !Number(out float y) || !Take(']')) return false;
                    points[count++] = new Vector2(x, y);
                } while (Take(','));
                return Take(']');
            }
        }
    }
}
