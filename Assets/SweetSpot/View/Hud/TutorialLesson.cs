using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Öğreticinin "oynatarak" öğrettiği tek hamle (saf C#, çekirdeğin yalnız genel API'si): hangi çiftin gösterileceği ve hamle oynandıktan
    /// sonra gerçek olaylardan çıkan dersler (hedef ne kadar ilerledi, düşen taşların kaçı şeritte önceden görünüyordu, kaç hamle kaldı).
    /// Metin ancak olaylardan doğrulanan şeyi söyler: şerit için hamleden ÖNCE kaydedilen önizleme ile düşen taşlar tek tek karşılaştırılır.
    /// </summary>
    public sealed class TutorialLesson
    {
        private readonly List<int>[] previewBefore;
        private readonly int[] progressBefore;
        private readonly int depth;

        private TutorialLesson(SwapMove move, GameSession session)
        {
            Move = move;
            depth = session.PreviewDepth;
            MovesBefore = session.MovesLeft;
            previewBefore = new List<int>[session.Level.Width];
            for (int c = 0; c < previewBefore.Length; c++) previewBefore[c] = new List<int>(session.GetPreview(c));
            progressBefore = session.Goals.ProgressSnapshot();
            GoalIndex = -1;
            StripFrom = -1;
            StripTo = -1;
        }

        /// <summary>Oyuncunun yapacağı hamle (halkalı iki taş).</summary>
        public SwapMove Move { get; }

        public int MovesBefore { get; }

        /// <summary>Hamle oynandı ve dersler kaydedildi mi.</summary>
        public bool Played { get; private set; }

        public int MovesAfter { get; private set; }

        /// <summary>Hamlenin ilerlettiği ilk hedefin sırası; ilerleme yoksa -1.</summary>
        public int GoalIndex { get; private set; }

        /// <summary>O hedefte bu hamleyle toplanan miktar.</summary>
        public int GoalCollected { get; private set; }

        /// <summary>O hedefte hamleden sonra kalan.</summary>
        public int GoalRemaining { get; private set; }

        public string GoalPieceId { get; private set; }

        public GoalKind GoalKind { get; private set; }

        /// <summary>Hamlede düşen taşlardan, hamleden önce şeritte aynı yuvada gösterilenle BİREBİR aynı olanların sayısı.</summary>
        public int ShownAndFell { get; private set; }

        /// <summary>Şeritte önceden görünen taşın düştüğü sütun aralığı (ilk, son); yoksa -1.</summary>
        public int StripFrom { get; private set; }

        public int StripTo { get; private set; }

        /// <summary>
        /// Gösterilecek hamleyi seçer: geçerli hamleler bir kopyada denenir; hedefi ilerleten, oyunu bitirmeyen ve düşen taşları şeridin
        /// gösterdiği derinliği aşmayan hamle öne alınır (öğretilecek üç şeyin üçü de bu tek hamlede görünsün). Eşitlikte listedeki ilk.
        /// Geçerli hamle yoksa null.
        /// </summary>
        public static TutorialLesson Plan(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            if (moves == null || moves.Count == 0) return null;
            int bestScore = int.MinValue;
            SwapMove best = moves[0];
            for (int i = 0; i < moves.Count; i++)
            {
                GameSession probe = session.Clone();
                MoveResult result = probe.TrySwap(moves[i].A, moves[i].B);
                if (!result.Accepted) continue;
                bool progress = false;
                bool cascade = false;
                int[] perColumn = new int[session.Level.Width];
                bool deep = false;
                foreach (BoardEvent e in result.Events)
                {
                    if (e is GoalProgressEvent) progress = true;
                    if (e.CascadeStep > 0) cascade = true;
                    SpawnEvent spawn = e as SpawnEvent;
                    if (spawn != null && ++perColumn[spawn.Column] > session.PreviewDepth) deep = true;
                }

                int score = (progress ? 8 : 0) + (probe.State == SessionState.Playing ? 4 : 0) + (deep ? 0 : 2) + (cascade ? 0 : 1);
                if (score <= bestScore) continue;
                bestScore = score;
                best = moves[i];
            }

            return new TutorialLesson(best, session);
        }

        /// <summary>İstenen takas gösterilen çift mi (iki yönde de).</summary>
        public bool IsTheMove(GridPos a, GridPos b)
        {
            return (a == Move.A && b == Move.B) || (a == Move.B && b == Move.A);
        }

        /// <summary>Hamle oynandı: dersleri gerçek olaylardan çıkarır.</summary>
        public void Learn(MoveResult result, GameSession after)
        {
            if (after == null) throw new ArgumentNullException(nameof(after));
            Played = true;
            MovesAfter = after.MovesLeft;
            int[] fellIn = new int[previewBefore.Length];
            foreach (BoardEvent e in result.Events)
            {
                GoalProgressEvent progress = e as GoalProgressEvent;
                if (progress != null && GoalIndex < 0)
                {
                    GoalIndex = progress.GoalIndex;
                    GoalInfo goal = after.Goals.GetGoal(progress.GoalIndex);
                    GoalPieceId = goal.PieceId;
                    GoalKind = goal.Kind;
                }

                SpawnEvent spawn = e as SpawnEvent;
                if (spawn == null || spawn.Column < 0 || spawn.Column >= fellIn.Length) continue;
                int slot = fellIn[spawn.Column]++;
                List<int> shown = previewBefore[spawn.Column];
                // Açık Dolum'da (RefillQueue) önizleme tanım gereği düşen taşla aynıdır; yine de varsaymıyoruz: önizlemeyi bozan bir dolum
                // kaynağında eşleşmeyen taş sayılmaz ve metin "önceden görünüyordu" demez (TutorialTests'te yalancı kaynakla ölçülür).
                if (slot >= depth || slot >= shown.Count || shown[slot] != spawn.PieceType) continue;
                ShownAndFell++;
                StripFrom = StripFrom < 0 ? spawn.Column : Math.Min(StripFrom, spawn.Column);
                StripTo = Math.Max(StripTo, spawn.Column);
            }

            if (GoalIndex >= 0)
            {
                // İlerleme olayı birikmiş toplamı taşır: bu hamlenin payı, hamleden önce kaydedilen ilerlemeyle farktır.
                int[] now = after.Goals.ProgressSnapshot();
                GoalCollected = Math.Max(0, now[GoalIndex] - progressBefore[GoalIndex]);
                GoalRemaining = after.Goals.GetGoal(GoalIndex).Remaining;
            }
        }
    }
}
