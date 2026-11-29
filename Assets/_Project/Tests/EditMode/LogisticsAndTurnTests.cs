using System;
using System.Collections.Generic;
using NUnit.Framework;
using Project.Core.Common;
using Project.Core.HexGrid;
using Project.Core.TurnSystem;

namespace Project.Core.Tests.EditMode
{
    [TestFixture]
    public sealed class LogisticsAndTurnTests
    {
        #region Fields
        private HexGridModel _gridModel;
        private SupplyLineSystem _supplyLineSystem;
        private BaseCampSystem _baseCampSystem;
        private WorldTurnState _turnState;
        private TurnResolutionManager _turnManager;
        #endregion

        #region Setup
        [SetUp]
        public void SetUp()
        {
            var hq = new HexCoordinates(0, 0);
            _gridModel = new HexGridModel();

            for (int q = -5; q <= 5; q++)
            {
                int rMin = Math.Max(-5, -q - 5);
                int rMax = Math.Min(5, -q + 5);
                for (int r = rMin; r <= rMax; r++)
                {
                    var coord = new HexCoordinates(q, r);
                    bool isHq = coord == hq;
                    _gridModel.AddTile(new HexTileData(
                        coord,
                        isHq ? Faction.DemonKing : Faction.Neutral,
                        isHq ? (TileFlags.IsTraversable | TileFlags.IsExplored | TileFlags.HasSupplyLine)
                             : TileFlags.IsTraversable));
                }
            }

            _supplyLineSystem = new SupplyLineSystem(_gridModel);
            _baseCampSystem = new BaseCampSystem(_gridModel, _supplyLineSystem);
            _turnState = new WorldTurnState(hq, maxWeeks: 208, initialAP: 3);
            _turnManager = new TurnResolutionManager(_turnState);
            _turnManager.RegisterHandler(new LogisticsHazardPhaseHandler(_gridModel, _supplyLineSystem));
        }
        #endregion

        #region Logistics & Camp Tests
        [Test]
        public void TryBuildBaseCamp_CapturesPathAndConnectsSupplyLine()
        {
            var campCoords = new HexCoordinates(3, 0);
            int dirtyNotificationCount = 0;
            _gridModel.OnTilesBatchUpdated += _ => dirtyNotificationCount++;

            var result = _baseCampSystem.TryBuildBaseCamp(campCoords, _turnState);

            Assert.That(result, Is.EqualTo(CampBuildFailureReason.None));
            Assert.That(_turnState.CurrentAP, Is.EqualTo(1));
            Assert.That(dirtyNotificationCount, Is.EqualTo(1));

            _gridModel.TryGetTile(campCoords, out var campTile);
            Assert.That(campTile.HasBaseCamp, Is.True);
            Assert.That(campTile.HasSupply, Is.True);
            Assert.That(campTile.Owner, Is.EqualTo(Faction.DemonKing));
        }

        [Test]
        public void RecalculateSupplyLines_WhenMiddleTileCapturedByEmpire_SeversForwardCampSupply()
        {
            var campCoords = new HexCoordinates(3, 0);
            _baseCampSystem.TryBuildBaseCamp(campCoords, _turnState);

            // 중간 경로 (1, 0)을 제국군이 점령 후 결산 1단계 실행
            _gridModel.CaptureTile(new HexCoordinates(1, 0), Faction.Empire);
            _turnManager.BeginWeekResolution();
            _turnManager.StepNextPhase(); // Step1_LogisticsHazard 실행

            _gridModel.TryGetTile(campCoords, out var severedCampTile);
            Assert.That(severedCampTile.HasBaseCamp, Is.True);
            Assert.That(severedCampTile.HasSupply, Is.False);
        }
        #endregion

        #region Turn Pipeline Tests
        [Test]
        public void StepNextPhase_CompletesAll6StepsAndRefillsAP()
        {
            _turnState.ConsumeAP(2);
            Assert.That(_turnState.CurrentAP, Is.EqualTo(1));

            Assert.That(_turnManager.BeginWeekResolution(), Is.True);

            for (int step = 0; step < 6; step++)
            {
                _turnManager.StepNextPhase();
            }

            Assert.That(_turnManager.CurrentPhase, Is.EqualTo(TurnPhase.PlayerAction));
            Assert.That(_turnState.CurrentWeek, Is.EqualTo(2));
            Assert.That(_turnState.CurrentAP, Is.EqualTo(3));
        }

        [Test]
        public void StepNextPhase_WhenExceedingMaxWeeks_TransitionsToGameOver()
        {
            _turnState.CurrentWeek = 208;
            bool gameOverTriggered = false;
            _turnManager.OnTimeLimitGameOver += () => gameOverTriggered = true;

            _turnManager.BeginWeekResolution();
            for (int step = 0; step < 6; step++)
            {
                _turnManager.StepNextPhase();
            }

            Assert.That(_turnManager.CurrentPhase, Is.EqualTo(TurnPhase.GameOver_TimeLimit));
            Assert.That(gameOverTriggered, Is.True);
        }
        #endregion
    }
}