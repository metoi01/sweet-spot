using System;
using System.Collections.Generic;
using System.Globalization;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Sim.Bots;

namespace SweetSpot.Sim.Runner
{
    /// <summary>
    /// Başsız koşucu: botu bir seviyeyi tohumla oynatır ve politikasız ham kaydı (<see cref="GameRecord"/>) üretir.
    /// Oyun <see cref="NoRescuePolicy"/> ile oynanır. Asıl hamleler bitince (kazanılmadıysa) oturum klonlanır,
    /// <see cref="GameSession.GrantMoves"/> ile <c>E_max = RescueLimits.MaxExtraMoves + N</c> hamle eklenir ve aynı bot
    /// hamle hamle sürer; her <c>e</c> için kalan hedef birimi ve birikimli kutlama metrikleri kaydedilir.
    /// Botlar <c>MovesLeft</c>'i okumadığı için "önce +R telafi, sonra +N devam" ile "tek seferde +(R+N)" aynı oyunu verir.
    /// </summary>
    public sealed class HeadlessRunner
    {
        private readonly PieceRegistry pieces;
        private readonly BoosterRecipeRegistry recipes;

        /// <param name="pieces">Bilinmeyen taşı (<see cref="MaskedOracle.RegisterUnknown"/>) içeren kayıt; seviyeler de bu kayıtla okunmuş olmalı.</param>
        public HeadlessRunner(PieceRegistry pieces, BoosterRecipeRegistry recipes)
        {
            this.pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
            this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
        }

        /// <summary>Tek oyun: seviye (önizleme derinliği seviyenin kendisindedir), bot ve tohum.</summary>
        public GameRecord Play(LevelDefinition level, IBot bot, long seed)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            GameSession session = new GameSession(level, seed, pieces, recipes, new NoRescuePolicy(), null);
            return PlayOut(session, bot);
        }

        /// <summary>
        /// Hazır bir oturumu baştan sona oynar: asıl hamleler, sonra (kazanılmadıysa) klonda E_max uzatma hamlesi.
        /// Oturum yeni olmalıdır (Playing ve hamle kullanılmamış); kayıt bu oturumun başlangıcına aittir.
        /// </summary>
        public static GameRecord PlayOut(GameSession session, IBot bot)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (bot == null) throw new ArgumentNullException(nameof(bot));
            if (session.State != SessionState.Playing) throw new ArgumentException("oturum Playing durumunda olmalı", nameof(session));

            int maxExtra = RescueLimits.MaxExtraMoves + session.Level.ContinueMoves;
            int totalUnits = session.Goals.TotalUnits;
            int maxDepth = 0;
            int boosters = 0;
            while (session.State == SessionState.Playing)
            {
                MoveResult result = Step(session, bot);
                maxDepth = Math.Max(maxDepth, CascadeStats.Depth(result.Events));
                boosters += CascadeStats.BoostersActivated(result.Events);
            }

            bool won = session.State == SessionState.Won;
            int remaining = session.Goals.RemainingUnits;
            int[] remainingByExtra = new int[maxExtra + 1];
            int[] depthByExtra = new int[maxExtra + 1];
            int[] boostersByExtra = new int[maxExtra + 1];
            remainingByExtra[0] = remaining;

            if (!won)
            {
                GameSession extension = session.Clone();
                extension.GrantMoves(maxExtra);
                int extDepth = 0;
                int extBoosters = 0;
                for (int e = 1; e <= maxExtra; e++)
                {
                    if (extension.State == SessionState.Playing)
                    {
                        MoveResult result = Step(extension, bot);
                        extDepth = Math.Max(extDepth, CascadeStats.Depth(result.Events));
                        extBoosters += CascadeStats.BoostersActivated(result.Events);
                    }
                    else if (extension.State != SessionState.Won)
                    {
                        throw new InvalidOperationException("uzatma oyunu beklenmedik durumda: " + extension.State);
                    }

                    remainingByExtra[e] = extension.Goals.RemainingUnits;
                    depthByExtra[e] = extDepth;
                    boostersByExtra[e] = extBoosters;
                }
            }

            return new GameRecord(session.Level.Id, bot.Name, session.PreviewDepth, session.Seed, won, session.MovesUsed,
                session.MovesLeft, remaining, totalUnits, GameRecord.FindMinExtraMovesToWin(remainingByExtra), remainingByExtra,
                maxDepth, boosters, depthByExtra, boostersByExtra);
        }

        /// <summary>
        /// Tüm deney: her seviye, her bot, her önizleme derinliği, her tohum (<c>FirstSeed .. FirstSeed + Seeds - 1</c>).
        /// Sıra belirlidir: seviye sırası, bot sırası, önizleme sırası, tohum artan. Tek iş parçacığı; sonuç tekrarlanabilir.
        /// </summary>
        /// <param name="progress">İsteğe bağlı: (biten oyun, toplam oyun).</param>
        public List<GameRecord> Run(ExperimentConfig config, IReadOnlyList<LevelDefinition> levels, Action<int, int> progress)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (levels == null) throw new ArgumentNullException(nameof(levels));
            int total = levels.Count * config.Bots.Count * config.Previews.Count * config.Seeds;
            List<GameRecord> records = new List<GameRecord>(total);
            int done = 0;
            for (int li = 0; li < levels.Count; li++)
            {
                for (int bi = 0; bi < config.Bots.Count; bi++)
                {
                    IBot bot = BotFactory.Create(config.Bots[bi]);
                    for (int pi = 0; pi < config.Previews.Count; pi++)
                    {
                        LevelDefinition variant = LevelVariants.WithPreview(levels[li], config.Previews[pi]);
                        for (int s = 0; s < config.Seeds; s++)
                        {
                            long seed = config.FirstSeed + s;
                            try
                            {
                                records.Add(Play(variant, bot, seed));
                            }
                            catch (Exception ex)
                            {
                                // Tek oyunun hatası uzun koşuyu durdurur; tanı için hangi oyun olduğu mesajda olmalı.
                                throw new InvalidOperationException("oyun başarısız: seviye " + levels[li].Id + ", bot " + bot.Name
                                    + ", önizleme " + config.Previews[pi].ToString(CultureInfo.InvariantCulture)
                                    + ", tohum " + seed.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message, ex);
                            }

                            done++;
                            if (progress != null) progress(done, total);
                        }
                    }
                }
            }

            return records;
        }

        private static MoveResult Step(GameSession session, IBot bot)
        {
            SwapMove move = bot.ChooseMove(session);
            MoveResult result = session.TrySwap(move.A, move.B);
            if (!result.Accepted)
                throw new InvalidOperationException("bot geçersiz hamle seçti (" + bot.Name + ", tohum " + session.Seed.ToString(CultureInfo.InvariantCulture) + ")");
            return result;
        }
    }
}
