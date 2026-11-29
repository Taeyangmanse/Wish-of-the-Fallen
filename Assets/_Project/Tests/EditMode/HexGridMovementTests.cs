using System;
using System.Collections.Generic;
using NUnit.Framework;
using Project.Core.Common;
using Project.Core.HexGrid;

namespace Project.Core.Tests.EditMode
{
    [TestFixture]
    public sealed class HexGridMovementTests
    {
        #region Fields
        private HexGridModel _gridModel;
        private AmbushCalculator _ambushCalculator;
        private ExpeditionMovementSystem _movementSystem;
        private List<HexCoordinates> _pathBuffer;
        #endregion

        #region Setup
        [SetUp]
        public void SetUp()
        {
            _gridModel = new HexGridModel();
            _ambushCalculator = new AmbushCalculator(new Random(42));
            _movementSystem = new ExpeditionMovementSystem(_gridModel, _ambushCalculator);
            _pathBuffer = new List<HexCoordinates>(32);

            // 반경 10 테스트 그리드 생성 (기본: 중립, 통행 가능, 미탐험)
            for (int q = -10; q <= 10; q++)
            {
                int rMin = Math.Max(-10, -q - 10);
                int rMax = Math.Min(10, -q + 10);
                for (int r = rMin; r <= rMax; r++)
                {
                    _gridModel.AddTile(new HexTileData(
                        new HexCoordinates(q, r),
                        Faction.Neutral,
                        TileFlags.IsTraversable));
                }
            }
        }
        #endregion

        #region Movement & Ambush Tests
        [Test]
        public void TryMoveExpedition_WildernessWithin4Hex_SucceedsAndCalculatesFogAmbush()
        {
            var start = new HexCoordinates(0, 0);
            var target = new HexCoordinates(3, 0); // 미탐험 타일 3칸 통과 -> 3 * 20% = 60%
            var context = new ExpeditionMovementContext(Faction.DemonKing, currentAP: 3);

            var result = _movementSystem.TryMoveExpedition(start, target, in context, _pathBuffer);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_pathBuffer.Count, Is.EqualTo(3));
            Assert.That(result.AmbushChance, Is.EqualTo(60));
            Assert.That(result.ConsumedAP, Is.EqualTo(2));
        }

        [Test]
        public void TryMoveExpedition_WildernessOver4Hex_FailsWithOutOfRange()
        {
            var start = new HexCoordinates(0, 0);
            var target = new HexCoordinates(5, 0); // 야지 한계(4칸) 초과
            var context = new ExpeditionMovementContext(Faction.DemonKing, currentAP: 3);

            var result = _movementSystem.TryMoveExpedition(start, target, in context, _pathBuffer);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.FailureReason, Is.EqualTo(MovementFailureReason.OutOfRange));
            Assert.That(_pathBuffer.Count, Is.EqualTo(0));
        }

        [Test]
        public void TryMoveExpedition_SupplyRouteUpTo16Hex_SucceedsWithZeroAmbush()
        {
            // (-8, 0) ~ (8, 0) 까지 16칸 연속 보급선 구성
            for (int q = -8; q <= 8; q++)
            {
                var coord = new HexCoordinates(q, 0);
                _gridModel.AddTile(new HexTileData(
                    coord,
                    Faction.DemonKing,
                    TileFlags.IsTraversable | TileFlags.IsExplored | TileFlags.HasSupplyLine));
            }

            var start = new HexCoordinates(-8, 0);
            var target = new HexCoordinates(8, 0);
            var context = new ExpeditionMovementContext(Faction.DemonKing, currentAP: 3);

            var result = _movementSystem.TryMoveExpedition(start, target, in context, _pathBuffer);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_pathBuffer.Count, Is.EqualTo(16));
            Assert.That(result.IsAmbushed, Is.False);
            Assert.That(result.AmbushChance, Is.EqualTo(0));
        }

        [Test]
        public void CalculateAmbush_HighFogCount_ClampsAtMaxCap90()
        {
            var (_, totalChance, _) = _ambushCalculator.CalculateAmbush(pathDistance: 6, ambushChanceReduction: 0);

            Assert.That(totalChance, Is.EqualTo(AmbushCalculator.MaxAmbushChanceCap));
        }
        #endregion

        #region Retreat Tests
        [Test]
        public void TryCalculateRetreat_PrefersOptimalSuppliedTileAtMinDistance()
        {
            var start = new HexCoordinates(0, 0);
            var safeRetreat = new HexCoordinates(3, 0);

            _gridModel.AddTile(new HexTileData(
                safeRetreat,
                Faction.DemonKing,
                TileFlags.IsTraversable | TileFlags.HasSupplyLine));

            var calculator = new RetreatCalculator();
            bool success = calculator.TryCalculateRetreat(
                start, Faction.DemonKing, _gridModel.Tiles, new Random(1),
                out var destination, out var failureReason);

            Assert.That(success, Is.True);
            Assert.That(failureReason, Is.EqualTo(RetreatFailureReason.None));
            Assert.That(destination, Is.EqualTo(safeRetreat));
        }

        [Test]
        public void TryCalculateRetreat_WhenCompletelySurrounded_ReturnsFailure()
        {
            var start = new HexCoordinates(0, 0);

            // 인접 6방향 모두 통행 불가(TileFlags.None)로 봉쇄
            for (int i = 0; i < 6; i++)
            {
                _gridModel.AddTile(new HexTileData(start.GetNeighbor(i), Faction.Empire, TileFlags.None));
            }

            var calculator = new RetreatCalculator();
            bool success = calculator.TryCalculateRetreat(
                start, Faction.DemonKing, _gridModel.Tiles, new Random(1),
                out _, out var failureReason);

            Assert.That(success, Is.False);
            Assert.That(failureReason, Is.EqualTo(RetreatFailureReason.CompletelySurrounded));
        }
        #endregion
    }
}