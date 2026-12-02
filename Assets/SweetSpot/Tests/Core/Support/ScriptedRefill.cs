using System;
using SweetSpot.Core.Rng;

namespace SweetSpot.Core.Tests.Support
{
    /// <summary>
    /// Test dolum kaynağı: her sütun kendi taş türü dizisini döngüyle verir. Fikstür tahtalarında dolumu elle belirler.
    /// </summary>
    public sealed class ScriptedRefill : IRefillSource
    {
        private readonly int[][] script;
        private readonly int[] taken;

        public ScriptedRefill(params int[][] perColumnTypes)
        {
            if (perColumnTypes == null || perColumnTypes.Length == 0) throw new ArgumentException("en az bir sütun dizisi gerekir");
            script = perColumnTypes;
            taken = new int[perColumnTypes.Length];
        }

        private ScriptedRefill(ScriptedRefill other)
        {
            script = other.script;
            taken = (int[])other.taken.Clone();
        }

        public int Take(int column, out int queueIndex)
        {
            queueIndex = taken[column];
            taken[column]++;
            int[] sequence = script[column];
            return sequence[queueIndex % sequence.Length];
        }

        public int Taken(int column)
        {
            return taken[column];
        }

        public int Peek(int column, int offset)
        {
            int[] sequence = script[column];
            return sequence[(taken[column] + offset) % sequence.Length];
        }

        public IRefillSource Clone()
        {
            return new ScriptedRefill(this);
        }
    }
}
