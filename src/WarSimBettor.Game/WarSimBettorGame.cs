using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using WarSimBettor.Core.Data;
using WarSimBettor.Core.Economy;
using WarSimBettor.Core.MapGen;
using WarSimBettor.Core.Models;
using WarSimBettor.Core.Persistence;
using WarSimBettor.Core.Simulation;
using WarSimBettor.Game.Audio;
using WarSimBettor.Game.Camera;
using WarSimBettor.Game.Rendering;
using WarSimBettor.Game.UI;

namespace WarSimBettor.Game;

public sealed class WarSimBettorGame : Microsoft.Xna.Framework.Game
{
    private const int VirtualWidth = 1920;
    private const int VirtualHeight = 1080;
    private const float MinimumBattleSpeed = 1;
    private const float MaximumBattleSpeed = 5;
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D? _pixel;
    private RenderTarget2D? _sceneRenderTarget;
    private Texture2D? _terrainTexture;
    private BattleMap? _terrainTextureMap;
    private Color[]? _terrainPixels;
    private Texture2D? _minimapTexture;
    private BattleMap? _minimapTextureMap;
    private Color[]? _minimapPixels;
    private float _minimapRefreshRemaining;
    private ProceduralSpriteAtlas? _sprites;
    private float _terrainRefreshRemaining;
    private SoundEffect? _explosionSound;
    private SoundEffectInstance[] _explosionAudioPool = [];
    private SoundEffect? _terrainExplosionSound;
    private SoundEffectInstance[] _terrainExplosionAudioPool = [];
    private ProceduralWarScore? _warScore;
    private float _musicVolume = 0.5f;
    private readonly List<BattleExplosion> _battleExplosions = [];
    private float _lastExplosionSoundTime = float.NegativeInfinity;
    private float _lastTerrainExplosionSoundTime = float.NegativeInfinity;
    private int _lastCrateredTileCount;
    private float _nightCycleOffset;
    private BattleMap? _map;
    private Camera2D? _camera;
    private BattleSimulator? _battle;
    private BettingEngine? _bettingEngine;
    private InterventionSystem? _interventionSystem;
    private readonly LiveOddsCalculator _liveOddsCalculator = new();
    private readonly ScoutingIntel _scoutingIntel = new();
    private readonly ArsenalShop _arsenalShop = new();
    private IReadOnlyList<Intervention>? _interventions;
    private IReadOnlyList<Country>? _countries;
    private LiveOddsSnapshot? _liveOdds;
    private float _liveWagerRemaining;
    private ScreenMode _screenMode = ScreenMode.PreBattle;
    private Country? _alliedCountry;
    private Country? _pactCountry;
    private IReadOnlyList<UnitDefinition>? _unitDefinitions;
    private PlayerProfile? _player;
    private BlackjackGame? _blackjack;
    private RouletteGame? _roulette;
    private PrizeWheelGame? _prizeWheel;
    private int _rouletteNumber = 7;
    private float _rouletteWheelRotation;
    private float _prizeWheelRotation;
    private float _rouletteWheelStartRotation;
    private float _rouletteWheelTargetRotation;
    private float _rouletteWheelSpinProgress = 1;
    private float _prizeWheelStartRotation;
    private float _prizeWheelTargetRotation;
    private float _prizeWheelSpinProgress = 1;
    private ScreenMode _arsenalReturnMode = ScreenMode.Intermission;
    private readonly LoanShark _loanShark = new();
    private SaveManager? _saveManager;
    private List<MatchRecord> _matchHistory = [];
    private bool _battleSettled;
    private bool _showBattleResults;
    private string? _battleResultsWinner;
    private string? _battleResultsWagerOutcome;
    private int _battleResultsPayout;
    private int _battleResultsNet;
    private float _battleSpeedMultiplier = 1;
    private bool _isDraggingBattleSpeedSlider;
    private BetSide _selectedSide = BetSide.Allied;
    private int _selectedStake = 100;
    private KeyboardState _previousKeyboard;
    private bool _previousLeftButtonDown;
    private string? _betMessage;
    private string? _intelMessage;
    private bool _intelUsed;
    private bool _showKeyLayout;
    private bool _showNewGameConfirmation;
    private string? _casinoMessage;
    private string? _arsenalMessage;
    private float _actionMessageRemaining;
    private int _interventionUsesRemaining = 3;
    private Faction _backedFaction = Faction.Allied;
    private float _fixedAccumulator;
    private int _lastScrollValue;
    private const int TileSize = 32;
    private static readonly string[] WarCorrespondentHeadlines =
    [
        "BREAKING: FIELD COMMAND REPORTS THAT THE FRONT HAS BECOME EXTREMELY FRONT-LIKE",
        "LIVE: SUPPLY CONVOY DELAYED AFTER TAKING A WRONG TURN THROUGH THE BATTLEFIELD",
        "WAR ROOM: LOCAL MALL FOOD COURT NOW LISTED AS A STRATEGIC OBJECTIVE",
        "FIELD REPORT: BOTH SIDES CLAIM THE SAME CRATER AS A DECISIVE TERRITORIAL GAIN"
    ];
    private static readonly Keys[] InterventionHotkeys =
    [
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5,
        Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0
    ];

    private enum ScreenMode
    {
        PreBattle,
        Battle,
        Casino,
        Intermission,
        Arsenal
    }

    public WarSimBettorGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "War Sim Bettor";
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = VirtualWidth;
        _graphics.PreferredBackBufferHeight = VirtualHeight;
        _graphics.PreferredBackBufferFormat = SurfaceFormat.Color;
        _graphics.PreferredDepthStencilFormat = DepthFormat.None;
        _graphics.IsFullScreen = false;
        Window.AllowUserResizing = true;
        _graphics.ApplyChanges();
        _camera = new Camera2D(
            VirtualWidth,
            VirtualHeight);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        GraphicsDevice.DeviceReset += HandleGraphicsDeviceReset;
        CreateSceneRenderTarget();
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
        _sprites = new ProceduralSpriteAtlas(GraphicsDevice);
        _explosionSound = CreateExplosionSound();
        _explosionAudioPool = Enumerable.Range(0, 6)
            .Select(_ => _explosionSound.CreateInstance())
            .ToArray();
        _terrainExplosionSound = CreateTerrainExplosionSound();
        _terrainExplosionAudioPool = Enumerable.Range(0, 4)
            .Select(_ => _terrainExplosionSound.CreateInstance())
            .ToArray();
        _warScore = new ProceduralWarScore();
        _warScore.Start();
        _map = new BiomeGenerator().Generate(seed: 1985);
        var dataLoader = new DataLoader();
        var countryPath = Path.Combine(AppContext.BaseDirectory, "data", "countries.json");
        var unitPath = Path.Combine(AppContext.BaseDirectory, "data", "units.json");
        var countries = dataLoader.LoadCountries(countryPath);
        var units = dataLoader.LoadUnits(unitPath);
        _unitDefinitions = units;
        _saveManager = new SaveManager();
        var savedData = _saveManager.Load();
        _matchHistory = savedData.MatchHistory;
        foreach (var country in countries)
        {
            if (savedData.Countries.TryGetValue(country.Id, out var savedCountry))
            {
                country.CurrentPower = savedCountry.CurrentPower;
                country.Wins = savedCountry.Wins;
                country.Losses = savedCountry.Losses;
            }
        }
        _countries = countries;
        SelectNextMatchup();
        if (_alliedCountry is null || _pactCountry is null)
        {
            throw new InvalidOperationException("The country roster must contain both factions.");
        }
        SetCommandCenterCountries(_map, _alliedCountry, _pactCountry);
        var interventionPath = Path.Combine(AppContext.BaseDirectory, "data", "interventions.json");
        _interventions = dataLoader.LoadInterventions(interventionPath);
        _player = savedData.Player;
        if (_player.UnlockedInterventions.Count == 0)
        {
            _player.UnlockedInterventions.AddRange(
                ["operation_fortitude", "enigma_intercept", "rasputitsa"]);
        }
        _bettingEngine = new BettingEngine(_player);
        _interventionSystem = new InterventionSystem(_player);
        _blackjack = new BlackjackGame(_player);
        _roulette = new RouletteGame(_player);
        _prizeWheel = new PrizeWheelGame(_player);
        _battle = new BattleSimulator(
            _map,
            [_alliedCountry, _pactCountry],
            units,
            seed: 1985,
            allCountries: _countries);
        _nightCycleOffset = 1985 % 180;
        _camera?.CenterOnWorld(
            new Vector2(
                _map.Width * TileSize * 0.5f,
                _map.Height * TileSize * 0.5f),
            _map.Width * TileSize,
            _map.Height * TileSize,
            VirtualWidth,
            VirtualHeight);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_camera is null)
        {
            base.Update(gameTime);
            return;
        }

        var mouse = Mouse.GetState();
        var mousePosition = ScaleMousePosition(mouse.Position);
        var keyboard = Keyboard.GetState();
        var clicked = mouse.LeftButton == ButtonState.Pressed && !_previousLeftButtonDown;
        var elapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        UpdateWheelAnimations(elapsedSeconds);
        _warScore?.Update(elapsedSeconds, CalculateBattleMusicIntensity());
        if (_showBattleResults)
        {
            if (clicked && BattleResultsButtonBounds().Contains(mousePosition))
            {
                _showBattleResults = false;
                _screenMode = ScreenMode.PreBattle;
                _betMessage = null;
            }

            _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.PreBattle)
        {
            UpdatePreBattleInput(
                mousePosition,
                keyboard,
                clicked,
                mouse.LeftButton == ButtonState.Pressed);
            _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Intermission)
        {
            UpdateIntermissionInput(mousePosition, clicked);
            _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Casino)
        {
            if (keyboard.IsKeyDown(Keys.Escape) && _previousKeyboard.IsKeyUp(Keys.Escape))
            {
                _screenMode = ScreenMode.PreBattle;
            }
            else
            {
                UpdateIntermissionInput(mousePosition, clicked);
            }
            _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Arsenal)
        {
            UpdateArsenalInput(mousePosition, clicked);
            _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
            _previousKeyboard = keyboard;
            base.Update(gameTime);
            return;
        }

        var battleSpeedSliderCaptured = _screenMode == ScreenMode.Battle &&
            _battle?.Status == BattleStatus.Running &&
            UpdateBattleSpeedSlider(
                mousePosition,
                mouse.LeftButton == ButtonState.Pressed,
                clicked);

        UpdateInterventionInput(mousePosition, keyboard);
        if (_actionMessageRemaining > 0)
        {
            _actionMessageRemaining = Math.Max(
                0,
                _actionMessageRemaining - (float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        if (!battleSpeedSliderCaptured)
        {
            _camera.Update(
                gameTime,
                VirtualWidth,
                VirtualHeight,
                mousePosition);
        }

        if (mouse.ScrollWheelValue != _lastScrollValue)
        {
            var delta = (mouse.ScrollWheelValue - _lastScrollValue) / 120f * 0.12f;
            _camera.ApplyZoom(delta, mousePosition.ToVector2(),
                VirtualWidth,
                VirtualHeight);
            _lastScrollValue = mouse.ScrollWheelValue;
        }

        if (!battleSpeedSliderCaptured &&
            clicked &&
            _map is not null &&
            MinimapBounds().Contains(mousePosition))
        {
            var minimap = MinimapBounds();
            var mapX = (mousePosition.X - minimap.X) / (float)minimap.Width * _map.Width * TileSize;
            var mapY = (mousePosition.Y - minimap.Y) / (float)minimap.Height * _map.Height * TileSize;
            _camera.CenterOnWorld(
                new Vector2(mapX, mapY),
                _map.Width * TileSize,
                _map.Height * TileSize,
                VirtualWidth,
                VirtualHeight);
        }

        if (!battleSpeedSliderCaptured && _liveWagerRemaining > 0 && clicked)
        {
            UpdateLiveWagerInput(mousePosition);
        }

        if (_battle is not null)
        {
            var actualDelta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_liveWagerRemaining > 0)
            {
                _liveWagerRemaining = Math.Max(
                    0,
                    _liveWagerRemaining - actualDelta);
            }

            var liveWindow = _battle.PendingLiveWagerWindow;
            if (liveWindow > 0)
            {
                _battle.ConsumeLiveWagerWindow();
                _liveWagerRemaining = 10.0f;
                _liveOdds = CalculateLiveOdds();
            }

            const float fixedStep = 1.0f / 60.0f;
            _fixedAccumulator += actualDelta;
            var battleSpeed = _battleSpeedMultiplier * (_liveWagerRemaining > 0 ? 0.25f : 1.0f);
            var stepCount = 0;
            while (_fixedAccumulator >= fixedStep && stepCount < 5)
            {
                var activeCommandCenters = _battle.Map.Structures
                    .Where(structure => structure.IsCommandCenter && !structure.IsDestroyed)
                    .ToArray();
                var previousUnits = _battle.Units
                    .Where(unit => !unit.IsDecoy)
                    .Select(unit => (Unit: unit, Position: new Vector2(unit.X, unit.Y)))
                    .ToArray();
                _battle.Update(fixedStep * battleSpeed);
                UpdateTerrainDestructionAudio();
                foreach (var commandCenter in activeCommandCenters.Where(structure => structure.IsDestroyed))
                {
                    AddBattleExplosion(
                        new Vector2(
                            commandCenter.X + commandCenter.Width / 2f,
                            commandCenter.Y + commandCenter.Height / 2f),
                        scale: 4,
                        forceSound: true);
                }

                var survivingUnits = _battle.Units.ToHashSet();
                foreach (var (unit, position) in previousUnits)
                {
                    if (!survivingUnits.Contains(unit))
                    {
                        AddBattleExplosion(position);
                    }
                }
                _fixedAccumulator -= fixedStep;
                stepCount++;
            }

            UpdateBattleExplosions(actualDelta);
            SettleBattleIfComplete();
        }

        _previousLeftButtonDown = mouse.LeftButton == ButtonState.Pressed;
        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_sceneRenderTarget is null || _spriteBatch is null)
        {
            DrawScene(gameTime);
            return;
        }

        GraphicsDevice.SetRenderTarget(_sceneRenderTarget);
        DrawScene(gameTime);
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(24, 27, 31));

        var viewport = GraphicsDevice.Viewport;
        var presentationBounds = GetPresentationBounds(viewport.Width, viewport.Height);
        if (presentationBounds.Width <= 0 || presentationBounds.Height <= 0)
        {
            return;
        }

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.Opaque,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_sceneRenderTarget, presentationBounds, Color.White);
        _spriteBatch.End();
    }

    private void DrawScene(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(24, 27, 31));
        if (_spriteBatch is null || _pixel is null || _map is null || _camera is null)
        {
            base.Draw(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.PreBattle)
        {
            DrawPreBattleMenu();
            DrawCrtOverlay();
            base.Draw(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Intermission)
        {
            DrawIntermission();
            DrawCrtOverlay();
            base.Draw(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Casino)
        {
            DrawIntermission();
            DrawCrtOverlay();
            base.Draw(gameTime);
            return;
        }

        if (_screenMode == ScreenMode.Arsenal)
        {
            DrawArsenal();
            DrawCrtOverlay();
            base.Draw(gameTime);
            return;
        }

        _terrainRefreshRemaining -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_terrainTextureMap != _map || _terrainTexture is null || _terrainRefreshRemaining <= 0)
        {
            RefreshTerrainTexture(_map);
            _terrainRefreshRemaining = 0.25f;
        }
        _minimapRefreshRemaining -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_minimapTextureMap != _map || _minimapTexture is null || _minimapRefreshRemaining <= 0)
        {
            RefreshMinimapTexture(_map);
            _minimapRefreshRemaining = 0.25f;
        }

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone,
            transformMatrix: _camera.GetTransform(
                VirtualWidth,
                VirtualHeight));

        var topLeft = _camera.ScreenToWorld(
            Vector2.Zero,
            VirtualWidth,
            VirtualHeight);
        var bottomRight = _camera.ScreenToWorld(
            new Vector2(
                VirtualWidth,
                VirtualHeight),
            VirtualWidth,
            VirtualHeight);

        _spriteBatch.Draw(
            _terrainTexture!,
            new Rectangle(0, 0, _map.Width * TileSize, _map.Height * TileSize),
            Color.White);

        foreach (var structure in _map.Structures)
        {
            var centerX = (structure.X + structure.Width * 0.5f) * TileSize;
            var centerY = (structure.Y + structure.Height * 0.5f) * TileSize;
            if (centerX < topLeft.X - TileSize * 8 ||
                centerX > bottomRight.X + TileSize * 8 ||
                centerY < topLeft.Y - TileSize * 8 ||
                centerY > bottomRight.Y + TileSize * 8)
            {
                continue;
            }

            var factionColor = structure.Faction switch
            {
                Faction.Allied => new Color(132, 184, 231),
                Faction.Pact => new Color(105, 47, 60),
                _ => new Color(190, 171, 122)
            };
            var structureColor = structure.IsDestroyed
                ? new Color(70, 65, 60)
                : factionColor;
            var structureTint = structure.Faction switch
            {
                Faction.Allied => new Color(233, 245, 255),
                Faction.Pact => new Color(169, 132, 140),
                _ => Color.White
            };

            var structureBounds = new Rectangle(
                structure.X * TileSize,
                structure.Y * TileSize,
                structure.Width * TileSize - 2,
                structure.Height * TileSize - 2);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(structureBounds.X + 4, structureBounds.Y + 6, structureBounds.Width, structureBounds.Height),
                new Color(10, 12, 12, 95));
            _spriteBatch.Draw(_sprites!.GetStructure(structure), structureBounds, structureTint);
            if (!structure.IsDestroyed && structure.Faction is not null)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(
                        structureBounds.X + 3,
                        structureBounds.Y + 3,
                        Math.Max(4, structureBounds.Width - 6),
                        Math.Max(3, structureBounds.Height / 10)),
                    structureColor);
            }
            if (!structure.IsDestroyed &&
                structure.IsCommandCenter &&
                structure.CountryId is not null)
            {
                var flagBounds = new Rectangle(
                    structureBounds.Center.X - 30,
                    structureBounds.Y + 5,
                    60,
                    36);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(flagBounds.X - 2, flagBounds.Y - 2, flagBounds.Width + 4, flagBounds.Height + 4),
                    new Color(18, 22, 24));
                _spriteBatch.Draw(
                    _sprites.GetCountryFlag(structure.CountryId),
                    flagBounds,
                    Color.White);
                DrawBorder(flagBounds, structureColor, 2);
            }

            if (!structure.IsDestroyed && structure.HitPoints < structure.MaxHitPoints)
            {
                var healthWidth = Math.Max(1, (structureBounds.Width - 6) * structure.HitPoints / structure.MaxHitPoints);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(structureBounds.X + 3, structureBounds.Y - 5, structureBounds.Width - 6, 3),
                    new Color(25, 30, 30));
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(structureBounds.X + 3, structureBounds.Y - 5, healthWidth, 3),
                    new Color(184, 176, 88));
                DrawStructureDamage(structure, structureBounds);
            }
        }

        foreach (var explosion in _battleExplosions)
        {
            DrawBattleExplosion(explosion);
        }

        if (_battle is not null)
        {
            foreach (var unit in _battle.Units)
            {
                var worldX = unit.X * TileSize;
                var worldY = unit.Y * TileSize;
                if (worldX < topLeft.X - TileSize ||
                    worldX > bottomRight.X + TileSize ||
                    worldY < topLeft.Y - TileSize ||
                    worldY > bottomRight.Y + TileSize)
                {
                    continue;
                }

                var sprite = _sprites!.GetUnit(unit.Definition.Role);
                var unitSize = Math.Max(sprite.Width, sprite.Height);
                DrawUnitSprite(unit, worldX, worldY, unitSize);
            }

            foreach (var projectile in _battle.Projectiles)
            {
                if (!projectile.Active)
                {
                    continue;
                }

                DrawProjectile(
                    projectile.StartX * TileSize,
                    projectile.StartY * TileSize,
                    projectile.EndX * TileSize,
                    projectile.EndY * TileSize);
            }
        }

        _spriteBatch.End();

        if (IsNightWatch())
        {
            DrawScreenTint(new Color(8, 14, 30, 78));
        }

        if (_liveWagerRemaining > 0 && _liveOdds is not null)
        {
            var panelRect = new Rectangle(
                (VirtualWidth - 820) / 2,
                20,
                820,
                150);
            _spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone);
            _spriteBatch.Draw(_pixel, panelRect, new Color(20, 24, 28));

            DrawBorder(panelRect, GetWarRoomAccentColor(), 3);
            DrawCenteredText(
                $"LIVE WAGER WINDOW  {_liveWagerRemaining:F0} SEC",
                panelRect.Center.X,
                panelRect.Y + 12,
                4,
                GetWarRoomAccentColor());
            DrawCenteredText(
                $"ALLIED {_liveOdds.AlliedOdds:F2}X                 PACT {_liveOdds.PactOdds:F2}X",
                panelRect.Center.X,
                panelRect.Y + 48,
                3,
                Color.White);
            var alliedWidth = (int)(180 * Math.Clamp(_liveOdds.MomentumScore, 0, 1));
            var pactWidth = 180 - alliedWidth;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(panelRect.X + 220, panelRect.Y + 75, alliedWidth, 8),
                new Color(98, 164, 230));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(panelRect.X + 400, panelRect.Y + 75, pactWidth, 8),
                new Color(220, 82, 86));
            _spriteBatch.End();

            _spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone);
            var centerX = VirtualWidth / 2;
            DrawMenuButton(
                new Rectangle(centerX - 390, 108, 250, 54),
                "BET ALLIED 100",
                new Color(45, 93, 142));
            DrawMenuButton(
                new Rectangle(centerX - 125, 108, 250, 54),
                "BET PACT 100",
                new Color(145, 54, 59));
            DrawMenuButton(
                new Rectangle(centerX + 140, 108, 250, 54),
                "SKIP",
                new Color(46, 56, 65));
            _spriteBatch.End();

            _spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(
                    panelRect.X + 20,
                    panelRect.Y + 144,
                    (int)(780 * Math.Clamp(_liveWagerRemaining / 10.0f, 0, 1)),
                    5),
                new Color(238, 192, 86));
            _spriteBatch.End();
        }

        if (_player is not null && _battle?.Status == BattleStatus.Running)
        {
            _spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone);
            DrawCenteredText(
                $"CREDITS {_player.Credits} ACTIONS {_interventionUsesRemaining} Q ALLIED E PACT 1-0 NUDGES",
                VirtualWidth / 2,
                VirtualHeight - 68,
                3,
                new Color(230, 230, 220));
            if (_actionMessageRemaining > 0 && !string.IsNullOrEmpty(_betMessage))
            {
                DrawCenteredText(
                    _betMessage,
                    VirtualWidth / 2,
                    VirtualHeight - 102,
                    3,
                    new Color(240, 198, 102));
            }
            _spriteBatch.End();
        }

        if (_battle is not null)
        {
            DrawBattleAnalytics(_battle.GetAnalyticsSnapshot());
            if (_screenMode == ScreenMode.Battle && _battle.Status == BattleStatus.Running)
            {
                DrawBattleSpeedControl();
            }
            DrawFocusedBaseHealth();
            DrawWarRoomSidebar();
        }

        var minimapRect = MinimapBounds();

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(
            _pixel,
            minimapRect,
            new Color(18, 22, 26));
        _spriteBatch.Draw(_minimapTexture!, minimapRect, Color.White);
        DrawBorder(minimapRect, new Color(157, 125, 62), 2);

        var viewTopLeft = _camera.ScreenToWorld(
            Vector2.Zero,
            VirtualWidth,
            VirtualHeight);
        var viewBottomRight = _camera.ScreenToWorld(
            new Vector2(VirtualWidth, VirtualHeight),
            VirtualWidth,
            VirtualHeight);
        var cameraRect = new Rectangle(
            minimapRect.X + (int)(viewTopLeft.X / (_map.Width * TileSize) * minimapRect.Width),
            minimapRect.Y + (int)(viewTopLeft.Y / (_map.Height * TileSize) * minimapRect.Height),
            Math.Max(1, (int)((viewBottomRight.X - viewTopLeft.X) / (_map.Width * TileSize) * minimapRect.Width)),
            Math.Max(1, (int)((viewBottomRight.Y - viewTopLeft.Y) / (_map.Height * TileSize) * minimapRect.Height)));
        var clippedCameraRect = Rectangle.Intersect(minimapRect, cameraRect);
        if (clippedCameraRect.Width > 0 && clippedCameraRect.Height > 0)
        {
            DrawBorder(clippedCameraRect, Color.White, 1);
        }

        _spriteBatch.End();
        if (_battle?.Status != BattleStatus.Running && !string.IsNullOrEmpty(_betMessage))
        {
            _spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone);
            var banner = new Rectangle(
                (VirtualWidth - 760) / 2,
                VirtualHeight - 80,
                760,
                52);
            _spriteBatch.Draw(_pixel, banner, new Color(20, 24, 28, 230));
            DrawBorder(banner, new Color(157, 125, 62), 2);
            DrawCenteredText(_betMessage, banner.Center.X, banner.Y + 12, 3, new Color(240, 198, 102));
            _spriteBatch.End();
        }
        DrawBattleNewsTicker();
        DrawCrtOverlay();
        if (_showBattleResults)
        {
            DrawBattleResultsPopup();
        }
        base.Draw(gameTime);
    }

    private void CreateSceneRenderTarget()
    {
        _sceneRenderTarget?.Dispose();
        _sceneRenderTarget = new RenderTarget2D(
            GraphicsDevice,
            VirtualWidth,
            VirtualHeight,
            false,
            SurfaceFormat.Color,
            DepthFormat.None);
    }

    private void HandleGraphicsDeviceReset(object? sender, EventArgs e) =>
        CreateSceneRenderTarget();

    private static Rectangle GetPresentationBounds(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return Rectangle.Empty;
        }

        var scale = Math.Min(width / (float)VirtualWidth, height / (float)VirtualHeight);
        var scaledWidth = (int)MathF.Round(VirtualWidth * scale);
        var scaledHeight = (int)MathF.Round(VirtualHeight * scale);
        return new Rectangle(
            (width - scaledWidth) / 2,
            (height - scaledHeight) / 2,
            scaledWidth,
            scaledHeight);
    }

    private void UpdateIntermissionInput(Point mousePosition, bool clicked)
    {
        if (!clicked || _player is null ||
            _blackjack is null || _roulette is null || _prizeWheel is null)
        {
            return;
        }

        var centerX = VirtualWidth / 2;
        var centerY = VirtualHeight / 2;
        var point = mousePosition;
        var blackjackY = centerY - 190;
        var blackjackButtons = new[]
        {
            new Rectangle(centerX - 450, blackjackY, 210, 70),
            new Rectangle(centerX - 220, blackjackY, 210, 70),
            new Rectangle(centerX + 10, blackjackY, 210, 70),
            new Rectangle(centerX + 240, blackjackY, 210, 70)
        };

        if (MenuButtonContains(point, blackjackButtons[0]))
        {
            _casinoMessage = _blackjack.StartRound(100)
                ? "BLACKJACK ROUND DEALT"
                : "CANNOT START BLACKJACK ROUND";
        }
        else if (MenuButtonContains(point, blackjackButtons[1]))
        {
            _casinoMessage = _blackjack.Hit() ? _blackjack.LastResult : "HIT IS NOT AVAILABLE";
        }
        else if (MenuButtonContains(point, blackjackButtons[2]))
        {
            _casinoMessage = _blackjack.Stand() ? _blackjack.LastResult : "STAND IS NOT AVAILABLE";
        }
        else if (MenuButtonContains(point, blackjackButtons[3]))
        {
            _casinoMessage = _blackjack.DoubleDown() ? _blackjack.LastResult : "DOUBLE DOWN IS NOT AVAILABLE";
        }
        else if (MenuButtonContains(point, RouletteButton(centerX, centerY, 0)))
        {
            SpinRoulette(RouletteBetType.Red);
        }
        else if (MenuButtonContains(point, RouletteButton(centerX, centerY, 1)))
        {
            SpinRoulette(RouletteBetType.Black);
        }
        else if (MenuButtonContains(point, RouletteButton(centerX, centerY, 2)))
        {
            SpinRoulette(RouletteBetType.Odd);
        }
        else if (MenuButtonContains(point, RouletteButton(centerX, centerY, 3)))
        {
            SpinRoulette(RouletteBetType.Even);
        }
        else if (MenuButtonContains(point, RouletteButton(centerX, centerY, 4)))
        {
            SpinRoulette(RouletteBetType.StraightUp, _rouletteNumber);
        }
        else if (MenuButtonContains(point, RouletteNumberButton(centerX, centerY, decrease: true)))
        {
            _rouletteNumber = (_rouletteNumber + 36) % 37;
        }
        else if (MenuButtonContains(point, RouletteNumberButton(centerX, centerY, decrease: false)))
        {
            _rouletteNumber = (_rouletteNumber + 1) % 37;
        }
        else if (MenuButtonContains(point, RouletteDozenButton(centerX, centerY, 0)))
        {
            SpinRoulette(RouletteBetType.FirstDozen);
        }
        else if (MenuButtonContains(point, RouletteDozenButton(centerX, centerY, 1)))
        {
            SpinRoulette(RouletteBetType.SecondDozen);
        }
        else if (MenuButtonContains(point, RouletteDozenButton(centerX, centerY, 2)))
        {
            SpinRoulette(RouletteBetType.ThirdDozen);
        }
        else if (MenuButtonContains(point, new Rectangle(centerX - 180, centerY + 112, 360, 64)))
        {
            var result = _prizeWheel.Spin();
            _casinoMessage = result?.Message ?? "NOT ENOUGH CREDITS TO SPIN";
            if (result is not null)
            {
                var sector = result.Prize switch
                {
                    PrizeType.DoubleCredits => 0,
                    PrizeType.Jackpot => 2,
                    PrizeType.InterventionToken => 3,
                    PrizeType.IntelPass => 5,
                    PrizeType.HalfRefund => 7,
                    _ => 9
                };
                StartWheelAnimation(
                    ref _prizeWheelRotation,
                    ref _prizeWheelStartRotation,
                    ref _prizeWheelTargetRotation,
                    ref _prizeWheelSpinProgress,
                    WheelLandingRotation(sector, 12));
            }
        }
        else if (MenuButtonContains(point, new Rectangle(centerX - 450, centerY + 190, 360, 60)))
        {
            _casinoMessage = _loanShark.TakeLoan(_player)
                ? "LOAN RECEIVED - 600 CREDITS DUE"
                : "LOAN UNAVAILABLE";
        }
        else if (MenuButtonContains(point, ArsenalButton(centerX, centerY)))
        {
            _arsenalMessage = null;
            _arsenalReturnMode = _screenMode;
            _screenMode = ScreenMode.Arsenal;
            return;
        }
        else if (MenuButtonContains(point, NextBattleButton(centerX, centerY)))
        {
            if (_screenMode == ScreenMode.Casino)
            {
                _screenMode = ScreenMode.PreBattle;
            }
            else
            {
                BeginNextBattle();
            }
            return;
        }
        else
        {
            return;
        }

        SaveCurrentState();
    }

    private void SpinRoulette(RouletteBetType type, int number = 0)
    {
        if (_roulette is null)
        {
            return;
        }

        var result = _roulette.Spin(new RouletteBet(type, 100, number));
        _casinoMessage = result is null
            ? "NOT ENOUGH CREDITS FOR ROULETTE"
            : $"{result.Color} {result.Number} - {(result.Won ? $"WIN {result.GrossPayout}" : "NO WIN")}";
        if (result is not null)
        {
            var sector = Array.IndexOf(
                ProceduralSpriteAtlas.EuropeanRouletteOrder.ToArray(),
                result.Number);
            StartWheelAnimation(
                ref _rouletteWheelRotation,
                ref _rouletteWheelStartRotation,
                ref _rouletteWheelTargetRotation,
                ref _rouletteWheelSpinProgress,
                WheelLandingRotation(sector, ProceduralSpriteAtlas.EuropeanRouletteOrder.Count));
        }
    }

    private void UpdateWheelAnimations(float elapsedSeconds)
    {
        UpdateWheelAnimation(
            ref _rouletteWheelRotation,
            ref _rouletteWheelStartRotation,
            ref _rouletteWheelTargetRotation,
            ref _rouletteWheelSpinProgress,
            elapsedSeconds);
        UpdateWheelAnimation(
            ref _prizeWheelRotation,
            ref _prizeWheelStartRotation,
            ref _prizeWheelTargetRotation,
            ref _prizeWheelSpinProgress,
            elapsedSeconds);
    }

    private static void StartWheelAnimation(
        ref float rotation,
        ref float startRotation,
        ref float targetRotation,
        ref float progress,
        float landingRotation)
    {
        startRotation = rotation;
        var shortestDelta = (landingRotation - rotation) % MathF.Tau;
        if (shortestDelta < 0)
        {
            shortestDelta += MathF.Tau;
        }

        targetRotation = rotation + MathF.Tau * 5 + shortestDelta;
        progress = 0;
    }

    private static void UpdateWheelAnimation(
        ref float rotation,
        ref float startRotation,
        ref float targetRotation,
        ref float progress,
        float elapsedSeconds)
    {
        if (progress >= 1)
        {
            return;
        }

        progress = Math.Min(1, progress + elapsedSeconds / 1.8f);
        var eased = 1 - MathF.Pow(1 - progress, 3);
        rotation = startRotation + (targetRotation - startRotation) * eased;
        if (progress >= 1)
        {
            rotation = targetRotation;
        }
    }

    private static float WheelLandingRotation(int segment, int segmentCount)
    {
        return MathF.PI * 1.5f - MathF.Tau * (segment + 0.5f) / segmentCount;
    }

    private static Rectangle RouletteButton(int centerX, int centerY, int index) =>
        new(centerX - 480 + index * 196, centerY - 70, 180, 62);

    private static Rectangle RouletteNumberButton(int centerX, int centerY, bool decrease) =>
        new(centerX + (decrease ? -475 : 335), centerY + 4, 140, 48);

    private static Rectangle RouletteDozenButton(int centerX, int centerY, int index) =>
        new(centerX - 315 + index * 210, centerY + 4, 195, 48);

    private static Rectangle NextBattleButton(int centerX, int centerY) =>
        new(centerX - 410, centerY + 280, 500, 80);

    private static Rectangle ArsenalButton(int centerX, int centerY) =>
        new(centerX + 110, centerY + 280, 300, 80);

    private void DrawIntermission()
    {
        if (_spriteBatch is null || _pixel is null || _player is null ||
            _blackjack is null || _roulette is null || _prizeWheel is null || _sprites is null)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        var centerX = width / 2;
        var centerY = height / 2;
        var panel = new Rectangle(centerX - 520, centerY - 400, 1040, 800);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(9, 12, 16, 238));
        _spriteBatch.Draw(_pixel, panel, new Color(27, 34, 41));
        DrawBorder(panel, GetWarRoomAccentColor(), 4);
        DrawCenteredText("OFFICERS MESS CASINO", centerX, panel.Y + 32, 7, GetWarRoomAccentColor());
        DrawCenteredText($"CREDITS {_player.Credits}     DEBT {_player.Debt}", centerX, centerY - 322, 3, Color.White);

        var blackjackY = centerY - 190;
        DrawMenuButton(new Rectangle(centerX - 450, blackjackY, 210, 70), "NEW BLACKJACK", new Color(66, 92, 75));
        DrawMenuButton(new Rectangle(centerX - 220, blackjackY, 210, 70), "HIT", new Color(57, 67, 74));
        DrawMenuButton(new Rectangle(centerX + 10, blackjackY, 210, 70), "STAND", new Color(57, 67, 74));
        DrawMenuButton(new Rectangle(centerX + 240, blackjackY, 210, 70), "DOUBLE DOWN", new Color(57, 67, 74));

        BitmapFont.Draw(_spriteBatch, _pixel, $"PLAYER  {_blackjack.PlayerTotal}", centerX - 440, centerY - 286, 2, new Color(196, 209, 199));
        var dealerTotal = _blackjack.Status == BlackjackStatus.PlayerTurn ? "?" : _blackjack.DealerTotal.ToString();
        BitmapFont.Draw(_spriteBatch, _pixel, $"DEALER  {dealerTotal}", centerX + 80, centerY - 286, 2, new Color(196, 209, 199));
        DrawPlayingCards(_blackjack.PlayerCards, centerX - 440, centerY - 260, false);
        DrawPlayingCards(
            _blackjack.DealerCards,
            centerX + 80,
            centerY - 260,
            _blackjack.Status == BlackjackStatus.PlayerTurn);
        if (_blackjack.Status == BlackjackStatus.Idle)
        {
            DrawCenteredText("START A ROUND - BLACKJACK PAYS 3:2", centerX, centerY - 222, 2, new Color(196, 209, 199));
        }

        DrawMenuButton(RouletteButton(centerX, centerY, 0), "RED", new Color(145, 54, 59));
        DrawMenuButton(RouletteButton(centerX, centerY, 1), "BLACK", new Color(38, 42, 45));
        DrawMenuButton(RouletteButton(centerX, centerY, 2), "ODD", new Color(57, 67, 74));
        DrawMenuButton(RouletteButton(centerX, centerY, 3), "EVEN", new Color(57, 67, 74));
        DrawMenuButton(
            RouletteButton(centerX, centerY, 4),
            $"STRAIGHT {_rouletteNumber}",
            new Color(76, 91, 67));
        DrawMenuButton(RouletteNumberButton(centerX, centerY, decrease: true), "NUM -", new Color(57, 67, 74));
        DrawMenuButton(RouletteDozenButton(centerX, centerY, 0), "FIRST DOZEN", new Color(57, 67, 74));
        DrawMenuButton(RouletteDozenButton(centerX, centerY, 1), "SECOND DOZEN", new Color(57, 67, 74));
        DrawMenuButton(RouletteDozenButton(centerX, centerY, 2), "THIRD DOZEN", new Color(57, 67, 74));
        DrawMenuButton(RouletteNumberButton(centerX, centerY, decrease: false), "NUM +", new Color(57, 67, 74));
        DrawCenteredText("EUROPEAN ROULETTE - BET 100 CREDITS",
            centerX, centerY + 58, 3, new Color(196, 209, 199));
        DrawCenteredText($"STRAIGHT NUMBER {_rouletteNumber} SELECT WITH NUM PLUS OR MINUS",
            centerX, centerY + 82, 2, new Color(160, 177, 181));

        const float wheelScale = 0.5f;
        var rouletteCenter = new Vector2(centerX - 420, centerY + 140);
        var prizeCenter = new Vector2(centerX + 420, centerY + 140);
        _spriteBatch.Draw(
            _sprites.RouletteWheel,
            rouletteCenter,
            null,
            Color.White,
            _rouletteWheelRotation,
            new Vector2(_sprites.RouletteWheel.Width / 2f, _sprites.RouletteWheel.Height / 2f),
            wheelScale,
            SpriteEffects.None,
            0);
        _spriteBatch.Draw(
            _sprites.PrizeWheel,
            prizeCenter,
            null,
            Color.White,
            _prizeWheelRotation,
            new Vector2(_sprites.PrizeWheel.Width / 2f, _sprites.PrizeWheel.Height / 2f),
            wheelScale,
            SpriteEffects.None,
            0);
        _spriteBatch.Draw(_pixel, new Rectangle((int)rouletteCenter.X - 4, (int)rouletteCenter.Y - 56, 8, 12), new Color(236, 199, 101));
        _spriteBatch.Draw(_pixel, new Rectangle((int)prizeCenter.X - 4, (int)prizeCenter.Y - 56, 8, 12), new Color(236, 199, 101));
        DrawMenuButton(
            new Rectangle(centerX - 180, centerY + 112, 360, 64),
            "SPIN PRIZE WHEEL 100",
            new Color(132, 99, 45));
        DrawMenuButton(
            new Rectangle(centerX - 450, centerY + 190, 360, 60),
            "TAKE 500 CREDIT LOAN",
            _player.Credits == 0 && _player.Debt == 0
                ? new Color(96, 65, 48)
                : new Color(51, 56, 59));
        DrawMenuButton(
            NextBattleButton(centerX, centerY),
            _screenMode == ScreenMode.Casino ? "RETURN TO BETTING" : "NEXT BATTLE",
            new Color(45, 93, 142));
        DrawMenuButton(
            ArsenalButton(centerX, centerY),
            "WAR ROOM",
            new Color(92, 82, 55));
        if (!string.IsNullOrEmpty(_casinoMessage))
        {
            DrawCenteredText(_casinoMessage, centerX, centerY + 255, 3, new Color(240, 198, 102));
        }
        if (!string.IsNullOrEmpty(_betMessage))
        {
            DrawCenteredText(_betMessage, centerX, centerY - 330, 3, new Color(240, 198, 102));
        }

        _spriteBatch.End();
    }

    private void UpdateArsenalInput(Point mousePosition, bool clicked)
    {
        if (!clicked || _player is null || _interventions is null)
        {
            return;
        }

        var centerX = VirtualWidth / 2;
        var centerY = VirtualHeight / 2;
        var point = mousePosition;
        if (ArsenalCloseButton(centerX, centerY).Contains(point))
        {
            _screenMode = _arsenalReturnMode;
            return;
        }

        if (WarRoomCosmeticButton(centerX, centerY, "arctic").Contains(point))
        {
            PurchaseOrEquipWarRoomCosmetic("arctic");
            return;
        }

        if (WarRoomCosmeticButton(centerX, centerY, "amber").Contains(point))
        {
            PurchaseOrEquipWarRoomCosmetic("amber");
            return;
        }

        if (IntelPassButton(centerX, centerY).Contains(point))
        {
            PurchaseIntelPass();
            return;
        }

        for (var index = 0; index < _interventions.Count; index++)
        {
            var intervention = _interventions[index];
            if (ArsenalUnlockButton(index, centerX, centerY).Contains(point))
            {
                PurchaseInterventionUnlock(intervention);
                return;
            }

            if (ArsenalTokenButton(index, centerX, centerY).Contains(point))
            {
                PurchaseInterventionToken(intervention);
                return;
            }
        }
    }

    private void DrawArsenal()
    {
        if (_spriteBatch is null || _pixel is null || _player is null || _interventions is null)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        var centerX = width / 2;
        var centerY = height / 2;
        var panel = new Rectangle(centerX - 560, centerY - 420, 1120, 840);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(9, 12, 16, 238));
        _spriteBatch.Draw(_pixel, panel, new Color(27, 34, 41));
        DrawBorder(panel, GetWarRoomAccentColor(), 4);
        DrawCenteredText("WAR ROOM ARSENAL", centerX, panel.Y + 20, 7, GetWarRoomAccentColor());
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            $"CREDITS {_player.Credits}   INTEL PASSES {_player.IntelPasses}",
            panel.X + 28,
            panel.Y + 75,
            3,
            Color.White);
        DrawMenuButton(
            IntelPassButton(centerX, centerY),
            $"BUY INTEL PASS {ArsenalShop.IntelPassPrice}",
            new Color(67, 83, 89));
        DrawCenteredText(
            "UNLOCK A NUDGE FOR 2X ITS COST; TOKENS PROVIDE ONE FREE DEPLOYMENT",
            centerX,
            panel.Y + 116,
            2,
            new Color(163, 183, 188));

        for (var index = 0; index < _interventions.Count; index++)
        {
            var intervention = _interventions[index];
            var card = ArsenalCard(index, centerX, centerY);
            var unlocked = _player.UnlockedInterventions.Contains(intervention.Id);
            _spriteBatch.Draw(_pixel, card, new Color(18, 24, 28));
            DrawBorder(card, unlocked ? new Color(112, 145, 105) : new Color(87, 100, 103), 2);
            BitmapFont.Draw(
                _spriteBatch,
                _pixel,
                intervention.Name.ToUpperInvariant(),
                card.X + 12,
                card.Y + 8,
                3,
                unlocked ? new Color(178, 213, 160) : new Color(223, 229, 228));
            BitmapFont.Draw(
                _spriteBatch,
                _pixel,
                $"DEPLOY COST {intervention.Cost} CR",
                card.X + 12,
                card.Y + 36,
                2,
                new Color(163, 183, 188));
            DrawMenuButton(
                ArsenalUnlockButton(index, centerX, centerY),
                unlocked ? "UNLOCKED" : $"UNLOCK {ArsenalShop.GetInterventionUnlockPrice(intervention)}",
                unlocked ? new Color(47, 77, 54) : new Color(61, 75, 66));
            var tokenCount = _player.OwnedInterventionTokens.Count(token => token == intervention.Id);
            DrawMenuButton(
                ArsenalTokenButton(index, centerX, centerY),
                unlocked ? $"BUY TOKEN {ArsenalShop.GetInterventionTokenPrice(intervention)}" : "UNLOCK FIRST",
                unlocked ? new Color(67, 83, 89) : new Color(48, 54, 57));
            if (tokenCount > 0)
            {
                BitmapFont.Draw(
                    _spriteBatch,
                    _pixel,
                    $"OWNED {tokenCount}",
                    card.Right - 78,
                    card.Y + 8,
                    1,
                    new Color(240, 198, 102));
            }
        }

        foreach (var cosmetic in new[] { ("arctic", "ARCTIC CRT"), ("amber", "AMBER CRT") })
        {
            var unlocked = _player.UnlockedWarRoomCosmetics.Contains(
                cosmetic.Item1,
                StringComparer.OrdinalIgnoreCase);
            var equipped = string.Equals(
                _player.ActiveWarRoomCosmetic,
                cosmetic.Item1,
                StringComparison.OrdinalIgnoreCase);
            DrawMenuButton(
                WarRoomCosmeticButton(centerX, centerY, cosmetic.Item1),
                equipped
                    ? $"EQUIPPED {cosmetic.Item2}"
                    : unlocked
                        ? $"EQUIP {cosmetic.Item2}"
                        : $"BUY {cosmetic.Item2} {ArsenalShop.WarRoomCosmeticPrice}",
                equipped ? GetWarRoomAccentColor() : new Color(67, 83, 89));
        }

        DrawMenuButton(
            ArsenalCloseButton(centerX, centerY),
            "BACK TO OFFICERS MESS",
            new Color(45, 93, 142));
        if (!string.IsNullOrEmpty(_arsenalMessage))
        {
            DrawCenteredText(_arsenalMessage, centerX, panel.Bottom - 100, 3, new Color(240, 198, 102));
        }
        _spriteBatch.End();
    }

    private void PurchaseInterventionUnlock(Intervention intervention)
    {
        if (_player is null)
        {
            return;
        }

        if (_player.UnlockedInterventions.Contains(intervention.Id))
        {
            _arsenalMessage = $"{intervention.Name.ToUpperInvariant()} ALREADY UNLOCKED";
            return;
        }

        if (!_arsenalShop.TryUnlockIntervention(_player, intervention))
        {
            _arsenalMessage = "NOT ENOUGH CREDITS";
            return;
        }

        _arsenalMessage = $"{intervention.Name.ToUpperInvariant()} UNLOCKED";
        SaveCurrentState();
    }

    private void PurchaseInterventionToken(Intervention intervention)
    {
        if (_player is null)
        {
            return;
        }

        if (!_player.UnlockedInterventions.Contains(intervention.Id))
        {
            _arsenalMessage = "UNLOCK THIS NUDGE BEFORE BUYING TOKENS";
            return;
        }

        if (!_arsenalShop.TryBuyInterventionToken(_player, intervention))
        {
            _arsenalMessage = "NOT ENOUGH CREDITS";
            return;
        }

        _arsenalMessage = $"{intervention.Name.ToUpperInvariant()} TOKEN PURCHASED";
        SaveCurrentState();
    }

    private void PurchaseIntelPass()
    {
        if (_player is null)
        {
            return;
        }

        if (!_arsenalShop.TryBuyIntelPass(_player))
        {
            _arsenalMessage = "NOT ENOUGH CREDITS";
            return;
        }

        _arsenalMessage = "INTEL PASS ADDED TO YOUR ACCOUNT";
        SaveCurrentState();
    }

    private static Rectangle ArsenalCard(int index, int centerX, int centerY) =>
        new(centerX - 514 + index % 2 * 510, centerY - 280 + index / 2 * 120, 500, 110);

    private static Rectangle ArsenalUnlockButton(int index, int centerX, int centerY)
    {
        var card = ArsenalCard(index, centerX, centerY);
        return new Rectangle(card.X + 10, card.Y + 66, 230, 36);
    }

    private static Rectangle ArsenalTokenButton(int index, int centerX, int centerY)
    {
        var card = ArsenalCard(index, centerX, centerY);
        return new Rectangle(card.X + 255, card.Y + 66, 235, 36);
    }

    private static Rectangle IntelPassButton(int centerX, int centerY) =>
        new(centerX + 200, centerY - 365, 330, 48);

    private static Rectangle WarRoomCosmeticButton(int centerX, int centerY, string cosmeticId) =>
        new(cosmeticId == "arctic" ? centerX - 520 : centerX + 200, centerY + 350, 320, 56);

    private static Rectangle ArsenalCloseButton(int centerX, int centerY) =>
        new(centerX - 180, centerY + 350, 360, 56);

    private void PurchaseOrEquipWarRoomCosmetic(string cosmeticId)
    {
        if (_player is null)
        {
            return;
        }

        var unlocked = _player.UnlockedWarRoomCosmetics.Contains(
            cosmeticId,
            StringComparer.OrdinalIgnoreCase);
        if (unlocked)
        {
            if (!_arsenalShop.TrySelectWarRoomCosmetic(_player, cosmeticId))
            {
                _arsenalMessage = "WAR ROOM COSMETIC COULD NOT BE EQUIPPED";
                return;
            }
        }
        else
        {
            if (!_arsenalShop.TryUnlockWarRoomCosmetic(_player, cosmeticId))
            {
                _arsenalMessage = "NOT ENOUGH CREDITS FOR COSMETIC";
                return;
            }

            if (!_arsenalShop.TrySelectWarRoomCosmetic(_player, cosmeticId))
            {
                _arsenalMessage = "WAR ROOM COSMETIC COULD NOT BE EQUIPPED";
                return;
            }
        }

        _arsenalMessage = "WAR ROOM DISPLAY UPDATED";
        SaveCurrentState();
    }

    private Color GetWarRoomAccentColor() =>
        _player?.ActiveWarRoomCosmetic.ToLowerInvariant() switch
        {
            "arctic" => new Color(92, 184, 218),
            "amber" => new Color(240, 170, 72),
            _ => new Color(157, 125, 62)
        };

    private void SettleBattleIfComplete()
    {
        if (_battleSettled ||
            _battle is null ||
            _battle.Status == BattleStatus.Running ||
            _bettingEngine is null ||
            _player is null ||
            _alliedCountry is null ||
            _pactCountry is null ||
            _saveManager is null)
        {
            return;
        }

        _battleSettled = true;
        var winningSide = _battle.Status == BattleStatus.AlliedVictory
            ? BetSide.Allied
            : BetSide.Pact;
        var totalWagered = _bettingEngine.Bets.Sum(bet => bet.Stake);
        var payout = _bettingEngine.Settle(winningSide);
        var winner = winningSide == BetSide.Allied ? _alliedCountry : _pactCountry;
        var loser = winningSide == BetSide.Allied ? _pactCountry : _alliedCountry;
        _battleResultsWinner = winner.Name;
        _battleResultsPayout = payout;
        _battleResultsNet = payout - totalWagered;
        _battleResultsWagerOutcome = totalWagered == 0
            ? "NO WAGER PLACED"
            : _battleResultsNet > 0
                ? "WAGER WON"
                : _battleResultsNet < 0
                    ? "WAGER LOST"
                    : "WAGER BREAK EVEN";
        _showBattleResults = true;
        var upset = winner.CurrentPower < loser.CurrentPower;
        winner.Wins++;
        winner.CurrentPower = Math.Min(1300, winner.CurrentPower + 10);
        loser.Losses++;
        loser.CurrentPower = Math.Max(300, loser.CurrentPower - 5);

        var totalStructures = _battle.Map.Structures.Count;
        var destroyedStructures = _battle.Map.Structures.Count(structure => structure.IsDestroyed);
        var destructionPercent = totalStructures == 0
            ? 0
            : destroyedStructures * 100.0f / totalStructures;
        _matchHistory.Add(new MatchRecord
        {
            Winner = winner.Id,
            Loser = loser.Id,
            Biome = _battle.Map.Tiles[0].Biome,
            Upset = upset,
            DestructionPercent = destructionPercent
        });

        SaveCurrentState();
        _betMessage =
            $"{winner.Name.ToUpperInvariant()} VICTORY - PAYOUT {payout} CREDITS - BANKROLL {_player.Credits}";
    }

    private void SaveCurrentState()
    {
        if (_saveManager is null || _player is null ||
            _alliedCountry is null || _pactCountry is null)
        {
            return;
        }

        _saveManager.Save(new SaveData
        {
            Player = _player,
            Countries = (_countries ?? [_alliedCountry, _pactCountry])
                .ToDictionary(country => country.Id),
            MatchHistory = _matchHistory
        });
    }

    private void BeginNextBattle()
    {
        if (_map is null || _player is null ||
            _countries is null || _unitDefinitions is null || _camera is null)
        {
            return;
        }

        SelectNextMatchup();
        if (_alliedCountry is null || _pactCountry is null)
        {
            return;
        }

        var seed = Environment.TickCount;
        _nightCycleOffset = Math.Abs(seed % 180);
        _battleExplosions.Clear();
        _lastExplosionSoundTime = float.NegativeInfinity;
        _lastTerrainExplosionSoundTime = float.NegativeInfinity;
        _map = new BiomeGenerator().Generate(seed: seed);
        SetCommandCenterCountries(_map, _alliedCountry, _pactCountry);
        _lastCrateredTileCount = _map.CrateredTileCount;
        _battle = new BattleSimulator(
            _map,
            [_alliedCountry, _pactCountry],
            _unitDefinitions,
            seed,
            _countries);
        _camera.CenterOnWorld(
            new Vector2(
                _map.Width * TileSize * 0.5f,
                _map.Height * TileSize * 0.5f),
            _map.Width * TileSize,
            _map.Height * TileSize,
            VirtualWidth,
            VirtualHeight);
        _bettingEngine = new BettingEngine(_player);
        _interventionSystem = new InterventionSystem(_player);
        _screenMode = ScreenMode.PreBattle;
        _battleSettled = false;
        _showBattleResults = false;
        _battleResultsWinner = null;
        _battleResultsWagerOutcome = null;
        _battleResultsPayout = 0;
        _battleResultsNet = 0;
        _interventionUsesRemaining = 3;
        _backedFaction = Faction.Allied;
        _intelUsed = false;
        _intelMessage = null;
        _liveOdds = null;
        _liveWagerRemaining = 0;
        _fixedAccumulator = 0;
        _betMessage = null;
        _casinoMessage = null;
        _arsenalMessage = null;
    }

    private static void SetCommandCenterCountries(
        BattleMap map,
        Country alliedCountry,
        Country pactCountry)
    {
        foreach (var commandCenter in map.Structures.Where(structure => structure.IsCommandCenter))
        {
            commandCenter.CountryId = commandCenter.Faction switch
            {
                Faction.Allied => alliedCountry.Id,
                Faction.Pact => pactCountry.Id,
                _ => null
            };
        }
    }

    private void SelectNextMatchup()
    {
        if (_countries is null)
        {
            return;
        }

        var alliedCountries = _countries
            .Where(country => country.Faction == Faction.Allied)
            .ToArray();
        var pactCountries = _countries
            .Where(country => country.Faction == Faction.Pact)
            .ToArray();
        if (alliedCountries.Length == 0 || pactCountries.Length == 0)
        {
            throw new InvalidOperationException("The country roster must contain both factions.");
        }

        _alliedCountry = alliedCountries[Random.Shared.Next(alliedCountries.Length)];
        _pactCountry = pactCountries[Random.Shared.Next(pactCountries.Length)];
    }

    private void UpdateInterventionInput(Point mousePosition, KeyboardState keyboard)
    {
        if (_interventionUsesRemaining <= 0 ||
            _interventions is null ||
            _interventionSystem is null ||
            _battle is null ||
            _camera is null)
        {
            return;
        }

        var oldKeyboard = _previousKeyboard;
        if (keyboard.IsKeyDown(Keys.Q) && oldKeyboard.IsKeyUp(Keys.Q))
        {
            _backedFaction = Faction.Allied;
        }
        else if (keyboard.IsKeyDown(Keys.E) && oldKeyboard.IsKeyUp(Keys.E))
        {
            _backedFaction = Faction.Pact;
        }

        string? interventionId = null;
        var hotkeyCount = Math.Min(InterventionHotkeys.Length, _interventions.Count);
        for (var index = 0; index < hotkeyCount; index++)
        {
            var hotkey = InterventionHotkeys[index];
            if (keyboard.IsKeyDown(hotkey) && oldKeyboard.IsKeyUp(hotkey))
            {
                interventionId = _interventions[index].Id;
                break;
            }
        }

        if (interventionId is null)
        {
            return;
        }

        var intervention = _interventions.FirstOrDefault(item => item.Id == interventionId);
        if (intervention is null)
        {
            return;
        }

        var worldPosition = _camera.ScreenToWorld(
            mousePosition.ToVector2(),
            VirtualWidth,
            VirtualHeight);
        var targetX = Math.Clamp(worldPosition.X / TileSize, 0, _battle.Map.Width - 1);
        var targetY = Math.Clamp(worldPosition.Y / TileSize, 0, _battle.Map.Height - 1);

        if (_interventionSystem.Execute(intervention, _battle, _backedFaction, targetX, targetY))
        {
            _interventionUsesRemaining--;
            _betMessage = $"{intervention.Name} DEPLOYED - {_player?.Credits ?? 0} CREDITS";
        }
        else
        {
            _betMessage = $"CANNOT DEPLOY {intervention.Name.ToUpperInvariant()}";
        }

        _actionMessageRemaining = 3;
    }

    private void UpdatePreBattleInput(
        Point mousePosition,
        KeyboardState keyboard,
        bool clicked,
        bool mouseDown)
    {
        var oldKeyboard = _previousKeyboard;
        if (_showKeyLayout)
        {
            if ((keyboard.IsKeyDown(Keys.Escape) && oldKeyboard.IsKeyUp(Keys.Escape)) ||
                (clicked && KeyLayoutCloseButton(
                    VirtualWidth / 2,
                    VirtualHeight / 2).Contains(mousePosition)))
            {
                _showKeyLayout = false;
            }

            return;
        }

        if (_showNewGameConfirmation)
        {
            if (keyboard.IsKeyDown(Keys.Escape) && oldKeyboard.IsKeyUp(Keys.Escape))
            {
                _showNewGameConfirmation = false;
            }
            else if (clicked)
            {
                var confirmationCenterX = VirtualWidth / 2;
                var confirmationCenterY = VirtualHeight / 2;
                if (NewGameConfirmButton(confirmationCenterX, confirmationCenterY).Contains(mousePosition))
                {
                    StartNewGame();
                }
                else if (NewGameCancelButton(confirmationCenterX, confirmationCenterY).Contains(mousePosition))
                {
                    _showNewGameConfirmation = false;
                }
            }

            return;
        }

        var centerX = VirtualWidth / 2;
        var centerY = VirtualHeight / 2;
        var volumeTrack = MusicVolumeTrack(centerX, centerY);
        if (mouseDown && volumeTrack.Contains(mousePosition))
        {
            _musicVolume = Math.Clamp(
                (mousePosition.X - volumeTrack.X) / (float)volumeTrack.Width,
                0,
                1);
            if (_warScore is not null)
            {
                _warScore.Volume = _musicVolume * 2;
            }
        }

        if (keyboard.IsKeyDown(Keys.Left) && oldKeyboard.IsKeyUp(Keys.Left))
        {
            _selectedSide = BetSide.Allied;
        }
        else if (keyboard.IsKeyDown(Keys.Right) && oldKeyboard.IsKeyUp(Keys.Right))
        {
            _selectedSide = BetSide.Pact;
        }

        if (keyboard.IsKeyDown(Keys.Up) && oldKeyboard.IsKeyUp(Keys.Up))
        {
            _selectedStake = Math.Min(5000, _selectedStake + 100);
        }
        else if (keyboard.IsKeyDown(Keys.Down) && oldKeyboard.IsKeyUp(Keys.Down))
        {
            _selectedStake = Math.Max(100, _selectedStake - 100);
        }

        if (keyboard.IsKeyDown(Keys.Enter) && oldKeyboard.IsKeyUp(Keys.Enter))
        {
            PlaceInitialBetAndStart();
        }
        else if (keyboard.IsKeyDown(Keys.I) && oldKeyboard.IsKeyUp(Keys.I))
        {
            RevealIntel();
        }
        else if (keyboard.IsKeyDown(Keys.C) && oldKeyboard.IsKeyUp(Keys.C))
        {
            _screenMode = ScreenMode.Casino;
            return;
        }

        if (!clicked)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        centerX = width / 2;
        centerY = height / 2;

        if (MenuButtonContains(mousePosition, PreBattleSideButton(centerX, centerY, BetSide.Allied)))
        {
            _selectedSide = BetSide.Allied;
        }
        else if (MenuButtonContains(mousePosition, PreBattleSideButton(centerX, centerY, BetSide.Pact)))
        {
            _selectedSide = BetSide.Pact;
        }
        else if (MenuButtonContains(mousePosition, PreBattleStakeButton(centerX, centerY, decrease: true)))
        {
            _selectedStake = Math.Max(100, _selectedStake - 100);
        }
        else if (MenuButtonContains(mousePosition, PreBattleStakeButton(centerX, centerY, decrease: false)))
        {
            _selectedStake = Math.Min(5000, _selectedStake + 100);
        }
        else if (MenuButtonContains(mousePosition, KeyLayoutButton(centerX, centerY)))
        {
            _showKeyLayout = true;
        }
        else if (MenuButtonContains(mousePosition, ScoutingIntelButton(centerX, centerY)))
        {
            RevealIntel();
        }
        else if (MenuButtonContains(mousePosition, NewGameButton(centerX, centerY)))
        {
            _showNewGameConfirmation = true;
        }
        else if (MenuButtonContains(mousePosition, CasinoEntryButton(centerX, centerY)))
        {
            _screenMode = ScreenMode.Casino;
        }
        else if (MenuButtonContains(mousePosition, new Rectangle(centerX - 410, centerY + 230, 820, 80)))
        {
            PlaceInitialBetAndStart();
        }
        else if (MenuButtonContains(mousePosition, new Rectangle(centerX - 410, centerY + 325, 820, 60)))
        {
            _screenMode = ScreenMode.Battle;
            _betMessage = "BATTLE COMMENCING - NO INITIAL WAGER";
        }
    }

    private void StartNewGame()
    {
        if (_player is null ||
            _countries is null ||
            _saveManager is null)
        {
            throw new InvalidOperationException("The game profile is not ready to reset.");
        }

        _player = new PlayerProfile
        {
            UnlockedInterventions = ["operation_fortitude", "enigma_intercept", "rasputitsa"]
        };
        foreach (var country in _countries)
        {
            country.CurrentPower = country.BasePower;
            country.Wins = 0;
            country.Losses = 0;
        }

        _matchHistory.Clear();
        _bettingEngine = new BettingEngine(_player);
        _interventionSystem = new InterventionSystem(_player);
        _blackjack = new BlackjackGame(_player);
        _roulette = new RouletteGame(_player);
        _prizeWheel = new PrizeWheelGame(_player);
        _selectedSide = BetSide.Allied;
        _selectedStake = 100;
        _intelUsed = false;
        _intelMessage = null;
        _showNewGameConfirmation = false;
        _showKeyLayout = false;

        SaveCurrentState();
        BeginNextBattle();
        _betMessage = "NEW GAME STARTED - 2500 CREDITS";
    }

    private void PlaceInitialBetAndStart()
    {
        if (_bettingEngine is null || _alliedCountry is null || _pactCountry is null)
        {
            return;
        }

        var odds = _bettingEngine.GetPreBattleOdds(_alliedCountry, _pactCountry);
        var decimalOdds = _selectedSide == BetSide.Allied
            ? odds.AlliedDecimalOdds
            : odds.PactDecimalOdds;
        if (!_bettingEngine.PlaceBet(new BetRecord(
                _selectedSide,
                _selectedStake,
                decimalOdds,
                IsLive: false)))
        {
            _betMessage = "INSUFFICIENT CREDITS OR INVALID WAGER";
            return;
        }

        _screenMode = ScreenMode.Battle;
        _betMessage = $"WAGER LOCKED AT {decimalOdds:F2}X";
    }

    private void RevealIntel()
    {
        if (_intelUsed ||
            _player is null ||
            _battle is null ||
            _alliedCountry is null ||
            _pactCountry is null)
        {
            return;
        }

        if (!_scoutingIntel.Purchase(_player, 150))
        {
            _betMessage = "NOT ENOUGH CREDITS FOR SCOUTING INTEL";
            return;
        }

        var alliedModifier = _battle.PowerRollModifiers[_alliedCountry.Id];
        var pactModifier = _battle.PowerRollModifiers[_pactCountry.Id];
        var alliedIntel = _scoutingIntel.RevealRoll(alliedModifier);
        var pactIntel = _scoutingIntel.RevealRoll(pactModifier);
        _intelMessage = $"ALLIED {alliedIntel.MinimumModifier:P0} TO {alliedIntel.MaximumModifier:P0}  PACT {pactIntel.MinimumModifier:P0} TO {pactIntel.MaximumModifier:P0}";
        _intelUsed = true;
    }

    private void UpdateLiveWagerInput(Point mousePosition)
    {
        if (_liveOdds is null || _bettingEngine is null)
        {
            return;
        }

        var centerX = VirtualWidth / 2;
        var buttonY = 108;
        if (MenuButtonContains(mousePosition, new Rectangle(centerX - 390, buttonY, 250, 54)))
        {
            PlaceLiveBet(BetSide.Allied, _liveOdds.AlliedOdds);
        }
        else if (MenuButtonContains(mousePosition, new Rectangle(centerX - 125, buttonY, 250, 54)))
        {
            PlaceLiveBet(BetSide.Pact, _liveOdds.PactOdds);
        }
        else if (MenuButtonContains(mousePosition, new Rectangle(centerX + 140, buttonY, 250, 54)))
        {
            _betMessage = "LIVE WAGER SKIPPED";
        }
        else
        {
            return;
        }

        _liveWagerRemaining = 0;
    }

    private void PlaceLiveBet(BetSide side, float odds)
    {
        if (_bettingEngine is null)
        {
            return;
        }

        _betMessage = _bettingEngine.PlaceBet(new BetRecord(side, 100, odds, IsLive: true))
            ? $"LIVE WAGER LOCKED AT {odds:F2}X"
            : "NOT ENOUGH CREDITS FOR LIVE WAGER";
    }

    private void DrawPreBattleMenu()
    {
        if (_spriteBatch is null || _pixel is null || _player is null ||
            _bettingEngine is null || _alliedCountry is null || _pactCountry is null)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        var centerX = width / 2;
        var centerY = height / 2;
        var panel = new Rectangle(centerX - 530, centerY - 460, 1060, 920);
        var odds = _bettingEngine.GetPreBattleOdds(_alliedCountry, _pactCountry);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(9, 12, 16, 238));
        _spriteBatch.Draw(_pixel, panel, new Color(27, 34, 41));
        DrawBorder(panel, GetWarRoomAccentColor(), 4);

        DrawCenteredText("WAR SIM BETTOR", centerX, panel.Y + 36, 8, GetWarRoomAccentColor());
        DrawCenteredText("PRE-BATTLE WAGER", centerX, panel.Y + 125, 5, Color.White);
        DrawCenteredText(
            $"{_alliedCountry.Name} VS {_pactCountry.Name}",
            centerX,
            panel.Y + 190,
            4,
            new Color(198, 206, 211));
        DrawCenteredText(
            $"ALLIED {odds.AlliedDecimalOdds:F2}X     PACT {odds.PactDecimalOdds:F2}X",
            centerX,
            panel.Y + 240,
            4,
            new Color(198, 206, 211));
        DrawCenteredText($"CREDITS {_player.Credits}", centerX, panel.Y + 282, 4, new Color(240, 198, 102));
        DrawMenuButton(CasinoEntryButton(centerX, centerY), "OFFICERS MESS", new Color(79, 75, 58));
        DrawMenuButton(NewGameButton(centerX, centerY), "NEW GAME", new Color(88, 65, 48));
        DrawMenuButton(
            ScoutingIntelButton(centerX, centerY),
            "SCOUT 150",
            _intelUsed ? new Color(63, 72, 76) : new Color(67, 83, 89));
        if (!string.IsNullOrEmpty(_intelMessage))
        {
            DrawCenteredText(_intelMessage, centerX, centerY - 100, 2, new Color(158, 197, 167));
        }
        DrawCenteredText("SELECT A SIDE TO BACK", centerX, centerY - 68, 4, Color.White);

        var alliedButton = PreBattleSideButton(centerX, centerY, BetSide.Allied);
        var pactButton = PreBattleSideButton(centerX, centerY, BetSide.Pact);
        DrawMenuButton(alliedButton, "BACK ALLIED", _selectedSide == BetSide.Allied
            ? new Color(45, 93, 142)
            : new Color(46, 56, 65));
        DrawMenuButton(pactButton, "BACK PACT", _selectedSide == BetSide.Pact
            ? new Color(145, 54, 59)
            : new Color(46, 56, 65));

        DrawCenteredText($"WAGER {_selectedStake} CREDITS", centerX, centerY + 78, 4, Color.White);
        DrawMenuButton(PreBattleStakeButton(centerX, centerY, decrease: true), "- 100", new Color(57, 67, 74));
        DrawMenuButton(PreBattleStakeButton(centerX, centerY, decrease: false), "+ 100", new Color(57, 67, 74));
        DrawMenuButton(
            KeyLayoutButton(centerX, centerY),
            "KEY LAYOUT",
            new Color(57, 75, 82));
        var volumeTrack = MusicVolumeTrack(centerX, centerY);
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            "MUSIC VOLUME",
            centerX - 410,
            centerY + 188,
            2,
            new Color(198, 206, 211));
        _spriteBatch.Draw(_pixel, volumeTrack, new Color(16, 21, 25));
        var volumeFill = new Rectangle(
            volumeTrack.X,
            volumeTrack.Y,
            (int)(volumeTrack.Width * _musicVolume),
            volumeTrack.Height);
        _spriteBatch.Draw(_pixel, volumeFill, GetWarRoomAccentColor());
        DrawBorder(volumeTrack, new Color(113, 127, 132), 2);
        var volumeKnob = new Rectangle(
            volumeTrack.X + (int)(volumeTrack.Width * _musicVolume) - 6,
            volumeTrack.Y - 5,
            12,
            volumeTrack.Height + 10);
        _spriteBatch.Draw(_pixel, volumeKnob, Color.White);
        DrawCenteredText(
            $"{Math.Round(_musicVolume * 100):0}%",
            centerX + 280,
            centerY + 188,
            2,
            Color.White);
        DrawMenuButton(
            new Rectangle(centerX - 410, centerY + 230, 820, 80),
            "PLACE WAGER AND START BATTLE",
            new Color(132, 99, 45));
        DrawMenuButton(
            new Rectangle(centerX - 410, centerY + 325, 820, 60),
            "START BATTLE WITHOUT A WAGER",
            new Color(46, 56, 65));

        DrawCenteredText("C CASINO   ARROWS SELECT SIDE / WAGER   ENTER TO PLACE", centerX, panel.Bottom - 50, 2,
            new Color(151, 164, 170));
        if (!string.IsNullOrEmpty(_betMessage))
        {
            DrawCenteredText(_betMessage, centerX, panel.Bottom - 26, 2, new Color(240, 198, 102));
        }

        if (_showKeyLayout)
        {
            DrawKeyLayoutPopup(centerX, centerY);
        }
        else if (_showNewGameConfirmation)
        {
            DrawNewGameConfirmationPopup(centerX, centerY);
        }

        _spriteBatch.End();
    }

    private void DrawNewGameConfirmationPopup(int centerX, int centerY)
    {
        var panel = new Rectangle(centerX - 390, centerY - 180, 780, 360);
        _spriteBatch!.Draw(_pixel!, new Rectangle(0, 0, VirtualWidth, VirtualHeight), new Color(0, 0, 0, 205));
        _spriteBatch.Draw(_pixel, panel, new Color(27, 34, 41));
        DrawBorder(panel, new Color(157, 125, 62), 4);
        DrawCenteredText("START A NEW GAME?", centerX, panel.Y + 42, 5, new Color(240, 198, 102));
        DrawCenteredText("RESET CREDITS TO 2500 AND CLEAR DEBT, RECORDS, UPGRADES", centerX, panel.Y + 112, 2, Color.White);
        DrawCenteredText("COUNTRY PROGRESS AND MATCH HISTORY WILL ALSO RESET", centerX, panel.Y + 148, 2, new Color(198, 206, 211));
        DrawMenuButton(NewGameConfirmButton(centerX, centerY), "RESET AND START", new Color(92, 75, 48));
        DrawMenuButton(NewGameCancelButton(centerX, centerY), "CANCEL", new Color(57, 67, 74));
    }

    private static Rectangle KeyLayoutButton(int centerX, int centerY) =>
        new(centerX + 220, centerY + 124, 210, 64);

    private static Rectangle NewGameButton(int centerX, int centerY) =>
        new(centerX - 120, centerY - 160, 240, 52);

    private static Rectangle NewGameConfirmButton(int centerX, int centerY) =>
        new(centerX - 350, centerY + 70, 300, 70);

    private static Rectangle NewGameCancelButton(int centerX, int centerY) =>
        new(centerX + 50, centerY + 70, 300, 70);

    private static Rectangle MusicVolumeTrack(int centerX, int centerY) =>
        new(centerX - 245, centerY + 199, 430, 18);

    private static Rectangle CasinoEntryButton(int centerX, int centerY) =>
        new(centerX - 490, centerY - 160, 240, 52);

    private static Rectangle ScoutingIntelButton(int centerX, int centerY) =>
        new(centerX + 250, centerY - 160, 220, 52);

    private static Rectangle PreBattleSideButton(int centerX, int centerY, BetSide side) =>
        new(side == BetSide.Allied ? centerX - 410 : centerX + 20, centerY - 25, 390, 90);

    private static Rectangle PreBattleStakeButton(int centerX, int centerY, bool decrease) =>
        new(centerX + (decrease ? -190 : 80), centerY + 124, 110, 64);

    private static Rectangle KeyLayoutCloseButton(int centerX, int centerY) =>
        new(centerX - 110, centerY + 330 - 62, 220, 48);

    private void DrawKeyLayoutPopup(int centerX, int centerY)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var viewportWidth = VirtualWidth;
        var viewportHeight = VirtualHeight;
        var panel = new Rectangle(centerX - 500, centerY - 330, 1000, 660);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewportWidth, viewportHeight), new Color(0, 0, 0, 210));
        _spriteBatch.Draw(_pixel, panel, new Color(27, 34, 41));
        DrawBorder(panel, new Color(157, 125, 62), 4);
        DrawCenteredText("KEY LAYOUT", centerX, panel.Y + 24, 7, new Color(240, 198, 102));

        var helpLines = new[]
        {
            "MENU CONTROLS",
            "LEFT RIGHT SELECT BACKING SIDE",
            "UP DOWN CHANGE WAGER",
            "ENTER PLACE WAGER",
            "I SCOUT THE POWER ROLL",
            "BATTLE CAMERA",
            "WASD OR ARROWS PAN",
            "LEFT OR MIDDLE HOLD DRAG TO PAN",
            "MOUSE WHEEL ZOOM",
            "BATTLE SUPPORT",
            "Q BACK ALLIED E BACK PACT",
            "1 OPERATION FORTITUDE DECOYS",
            "2 ENIGMA INTERCEPT",
            "3 RASPUTITSA SLOWS GROUND UNITS",
            "4 BERLIN AIRLIFT HEALS FRIENDLY UNITS",
            "5 DOOLITTLE MORALE STRIKE",
            "6 OPERATION BODYGUARD",
            "7 SCORCHED EARTH",
            "8 OPERATION MINCEMEAT",
            "9 WINDOW / CHAFF DROP",
            "0 NAVAJO CODE TALKERS",
            "LIVE WAGERS CLICK ALLIED PACT OR SKIP"
        };

        for (var i = 0; i < helpLines.Length; i++)
        {
            DrawCenteredText(
                helpLines[i],
                centerX,
                panel.Y + 78 + i * 23,
                3,
                i is 0 or 5 or 9 ? new Color(240, 198, 102) : new Color(223, 229, 228));
        }

        var closeBounds = KeyLayoutCloseButton(centerX, centerY);
        DrawMenuButton(closeBounds, "CLOSE ESC", new Color(57, 67, 74));
    }

    private void DrawMenuButton(Rectangle bounds, string text, Color fill)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, bounds, fill);
        DrawBorder(bounds, new Color(113, 127, 132), 2);
        DrawCenteredText(text, bounds.Center.X, bounds.Center.Y - 10, 4, Color.White);
    }

    private void DrawCenteredText(string text, int centerX, int y, int scale, Color color)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var textWidth = text.Length * 4 * scale - scale;
        BitmapFont.Draw(_spriteBatch, _pixel, text, centerX - textWidth / 2, y, scale, color);
    }

    private void DrawPlayingCards(
        IReadOnlyList<PlayingCard> cards,
        int startX,
        int y,
        bool concealDealerHoleCard)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        const int cardWidth = 38;
        const int cardHeight = 52;
        const int gap = 7;
        for (var index = 0; index < cards.Count; index++)
        {
            var bounds = new Rectangle(startX + index * (cardWidth + gap), y, cardWidth, cardHeight);
            var concealed = concealDealerHoleCard && index == 1;
            _spriteBatch.Draw(_pixel, bounds, concealed ? new Color(50, 79, 91) : new Color(224, 219, 199));
            DrawBorder(bounds, new Color(31, 39, 39), 2);
            if (concealed)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.X + 7, bounds.Y + 7, bounds.Width - 14, bounds.Height - 14),
                    new Color(77, 111, 121));
                DrawBorder(
                    new Rectangle(bounds.X + 7, bounds.Y + 7, bounds.Width - 14, bounds.Height - 14),
                    new Color(163, 183, 166),
                    1);
                continue;
            }

            var card = cards[index];
            var suit = card.Suit switch
            {
                CardSuit.Clubs => "C",
                CardSuit.Diamonds => "D",
                CardSuit.Hearts => "H",
                _ => "S"
            };
            var ink = card.Suit is CardSuit.Diamonds or CardSuit.Hearts
                ? new Color(170, 45, 43)
                : new Color(29, 37, 38);
            BitmapFont.Draw(_spriteBatch, _pixel, card.Rank, bounds.X + 4, bounds.Y + 4, 2, ink);
            BitmapFont.Draw(_spriteBatch, _pixel, suit, bounds.X + 4, bounds.Y + 27, 3, ink);
        }
    }

    private void DrawBattleAnalytics(BattleAnalyticsSnapshot stats)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var minutes = (int)(stats.DurationSeconds / 60);
        var seconds = (int)stats.DurationSeconds % 60;
        var panel = new Rectangle(12, 12, 340, 258);
        var lines = new[]
        {
            $"BATTLE {minutes:00}:{seconds:00}",
            $"ALLIED U {stats.AlliedUnitsAlive} K {stats.AlliedKills} L {stats.AlliedLosses}",
            $"PACT U {stats.PactUnitsAlive} K {stats.PactKills} L {stats.PactLosses}",
            $"COST LOST A {stats.AlliedUnitCostLost} P {stats.PactUnitCostLost}",
            $"DISTANCE A {stats.AlliedDistanceTravelled:0} P {stats.PactDistanceTravelled:0}",
            $"GROUND A {stats.AlliedGroundCellsHeld} P {stats.PactGroundCellsHeld} C {stats.ContestedGroundCells}",
            $"FORCE A {stats.AlliedUnitValueRemaining} P {stats.PactUnitValueRemaining}",
            $"BASES DESTROYED A {stats.AlliedStructuresDestroyed} P {stats.PactStructuresDestroyed}"
        };
        var legend = new[]
        {
            "U ALIVE K KILLED L LOST",
            "COST LOST UNIT SPAWN POINTS",
            "DISTANCE MEASURED IN TILES",
            "GROUND A P HELD CELLS C CONTESTED",
            "FORCE REMAINING UNIT VALUE",
            "BASES DESTROYED STRUCTURES"
        };

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, panel, new Color(16, 20, 23, 235));
        DrawBorder(panel, GetWarRoomAccentColor(), 2);
        for (var i = 0; i < lines.Length; i++)
        {
            BitmapFont.Draw(
                _spriteBatch,
                _pixel,
                lines[i],
                panel.X + 12,
                panel.Y + 9 + i * 18,
                2,
                i == 0 ? GetWarRoomAccentColor() : new Color(223, 229, 228));
        }
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 10, panel.Y + 151, panel.Width - 20, 1),
            GetWarRoomAccentColor());
        for (var i = 0; i < legend.Length; i++)
        {
            BitmapFont.Draw(
                _spriteBatch,
                _pixel,
                legend[i],
                panel.X + 12,
                panel.Y + 158 + i * 15,
                2,
                new Color(163, 183, 188));
        }
        _spriteBatch.End();
    }

    private void DrawBattleSpeedControl()
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var panel = BattleSpeedPanelBounds();
        var trackX = panel.X + 20;
        var trackY = panel.Y + 50;
        var trackWidth = panel.Width - 40;
        var progress = (_battleSpeedMultiplier - MinimumBattleSpeed) /
            (MaximumBattleSpeed - MinimumBattleSpeed);
        var knobCenterX = trackX + (int)(trackWidth * progress);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, panel, new Color(16, 20, 23, 235));
        DrawBorder(panel, GetWarRoomAccentColor(), 2);
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            "BATTLE SPEED",
            panel.X + 12,
            panel.Y + 9,
            2,
            new Color(223, 229, 228));
        var percentage = $"{(int)MathF.Round(_battleSpeedMultiplier * 100)}%";
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            percentage,
            panel.Right - 12 - percentage.Length * 8,
            panel.Y + 9,
            2,
            GetWarRoomAccentColor());
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(trackX, trackY, trackWidth, 8),
            new Color(64, 74, 77));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(trackX, trackY, (int)(trackWidth * progress), 8),
            GetWarRoomAccentColor());
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(knobCenterX - 7, trackY - 5, 14, 18),
            new Color(240, 218, 164));
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            "1X",
            panel.X + 12,
            panel.Y + 68,
            2,
            new Color(163, 183, 188));
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            "5X",
            panel.Right - 12 - 16,
            panel.Y + 68,
            2,
            new Color(163, 183, 188));
        _spriteBatch.End();
    }

    private void DrawBattleResultsPopup()
    {
        if (_spriteBatch is null || _pixel is null ||
            _battleResultsWinner is null || _battleResultsWagerOutcome is null)
        {
            return;
        }

        var centerX = VirtualWidth / 2;
        var panel = new Rectangle(centerX - 450, 265, 900, 550);
        var resultColor = _battleResultsNet > 0
            ? new Color(142, 204, 157)
            : _battleResultsNet < 0
                ? new Color(224, 126, 111)
                : new Color(240, 198, 102);
        var netLine = _battleResultsNet > 0
            ? $"NET GAIN: +{_battleResultsNet} CREDITS"
            : _battleResultsNet < 0
                ? $"NET LOSS: {Math.Abs(_battleResultsNet)} CREDITS"
                : "NET RESULT: 0 CREDITS";

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, VirtualWidth, VirtualHeight),
            new Color(0, 0, 0, 210));
        _spriteBatch.Draw(_pixel, panel, new Color(22, 29, 34));
        DrawBorder(panel, GetWarRoomAccentColor(), 4);
        DrawCenteredText("BATTLE RESULTS", centerX, panel.Y + 35, 6, GetWarRoomAccentColor());
        DrawCenteredText(
            $"{_battleResultsWinner.ToUpperInvariant()} WINS",
            centerX,
            panel.Y + 120,
            4,
            Color.White);
        DrawCenteredText(
            _battleResultsWagerOutcome,
            centerX,
            panel.Y + 205,
            4,
            resultColor);
        DrawCenteredText(
            $"PAYOUT: {_battleResultsPayout} CREDITS",
            centerX,
            panel.Y + 270,
            3,
            new Color(223, 229, 228));
        DrawCenteredText(netLine, centerX, panel.Y + 315, 3, resultColor);
        DrawCenteredText(
            $"BANKROLL: {_player?.Credits ?? 0} CREDITS",
            centerX,
            panel.Y + 360,
            3,
            new Color(240, 198, 102));
        DrawMenuButton(
            BattleResultsButtonBounds(),
            "RETURN TO MAIN MENU",
            new Color(81, 93, 79));
        DrawCenteredText(
            "CLICK TO CONTINUE",
            centerX,
            panel.Y + 505,
            2,
            new Color(163, 183, 188));
        _spriteBatch.End();
    }

    private static Rectangle BattleResultsButtonBounds() =>
        new(VirtualWidth / 2 - 240, 265 + 405, 480, 72);

    private bool UpdateBattleSpeedSlider(Point mousePosition, bool leftButtonDown, bool clicked)
    {
        if (clicked && BattleSpeedSliderHitBounds().Contains(mousePosition))
        {
            _isDraggingBattleSpeedSlider = true;
        }

        if (!_isDraggingBattleSpeedSlider)
        {
            return false;
        }

        if (leftButtonDown)
        {
            var track = BattleSpeedTrackBounds();
            var progress = Math.Clamp((mousePosition.X - track.X) / (float)track.Width, 0, 1);
            _battleSpeedMultiplier = MinimumBattleSpeed +
                progress * (MaximumBattleSpeed - MinimumBattleSpeed);
        }
        else
        {
            _isDraggingBattleSpeedSlider = false;
        }

        return true;
    }

    private static Rectangle BattleSpeedPanelBounds() => new(12, 282, 340, 92);

    private static Rectangle BattleSpeedTrackBounds()
    {
        var panel = BattleSpeedPanelBounds();
        return new Rectangle(panel.X + 20, panel.Y + 50, panel.Width - 40, 8);
    }

    private static Rectangle BattleSpeedSliderHitBounds()
    {
        var track = BattleSpeedTrackBounds();
        return new Rectangle(track.X - 8, track.Y - 10, track.Width + 16, 28);
    }

    private void DrawFocusedBaseHealth()
    {
        if (_spriteBatch is null || _pixel is null || _battle is null || _camera is null ||
            _camera.Zoom < 0.3f)
        {
            return;
        }

        var focusedBase = _battle.Map.Structures
            .Where(structure => structure.IsCommandCenter)
            .Select(structure => new
            {
                Structure = structure,
                CenterX = (structure.X + structure.Width * 0.5f) * TileSize,
                CenterY = (structure.Y + structure.Height * 0.5f) * TileSize
            })
            .Select(candidate => new
            {
                candidate.Structure,
                candidate.CenterX,
                candidate.CenterY,
                DistanceSquared = Vector2.DistanceSquared(
                    _camera.Position,
                    new Vector2(candidate.CenterX, candidate.CenterY))
            })
            .OrderBy(candidate => candidate.DistanceSquared)
            .FirstOrDefault();

        const float focusRadius = TileSize * 28;
        if (focusedBase is null || focusedBase.DistanceSquared > focusRadius * focusRadius)
        {
            return;
        }

        var structure = focusedBase.Structure;
        var panel = new Rectangle(12, 282, 460, 92);
        var factionColor = structure.Faction == Faction.Allied
            ? new Color(132, 184, 231)
            : new Color(169, 82, 91);
        var healthRatio = structure.MaxHitPoints <= 0
            ? 0
            : Math.Clamp(structure.HitPoints / (float)structure.MaxHitPoints, 0, 1);
        var bar = new Rectangle(panel.X + 12, panel.Y + 62, panel.Width - 24, 16);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, panel, new Color(16, 20, 23, 240));
        DrawBorder(panel, factionColor, 2);
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            $"{structure.Faction?.ToString().ToUpperInvariant()} COMMAND CENTER",
            panel.X + 12,
            panel.Y + 10,
            2,
            factionColor);
        BitmapFont.Draw(
            _spriteBatch,
            _pixel,
            structure.IsDestroyed
                ? "DESTROYED"
                : $"HEALTH {structure.HitPoints:N0} / {structure.MaxHitPoints:N0}",
            panel.X + 12,
            panel.Y + 34,
            2,
            structure.IsDestroyed ? new Color(214, 96, 82) : Color.White);
        _spriteBatch.Draw(_pixel, bar, new Color(35, 40, 42));
        if (healthRatio > 0)
        {
            var healthColor = healthRatio > 0.5f
                ? new Color(112, 190, 110)
                : healthRatio > 0.25f
                    ? new Color(226, 172, 65)
                    : new Color(216, 77, 65);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bar.X, bar.Y, (int)(bar.Width * healthRatio), bar.Height),
                healthColor);
        }
        _spriteBatch.End();
    }

    private void DrawBorder(Rectangle bounds, Color color, int thickness)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }

    private void DrawUnitSprite(SimUnit unit, float worldX, float worldY, int unitSize)
    {
        if (_spriteBatch is null || _pixel is null || _camera is null || _sprites is null)
        {
            return;
        }

        var factionColor = unit.Faction == Faction.Allied
            ? new Color(218, 234, 246)
            : new Color(143, 78, 88);
        var unitColor = unit.VeterancyLevel switch
        {
            2 => new Color(255, 218, 145),
            1 => Color.Lerp(factionColor, Color.White, 0.2f),
            _ => factionColor
        };
        var sprite = _sprites.GetUnit(unit.Definition.Role);
        _spriteBatch.Draw(
            sprite,
            new Vector2(worldX, worldY),
            null,
            unitColor,
            unit.FacingRadians,
            new Vector2(sprite.Width / 2f, sprite.Height / 2f),
            1,
            SpriteEffects.None,
            0);

        if (_camera.Zoom >= 0.65f)
        {
            var healthWidth = Math.Max(8, sprite.Width);
            var healthFill = Math.Max(1, healthWidth * Math.Max(0, unit.HitPoints) / unit.Definition.HitPoints);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)worldX - healthWidth / 2, (int)worldY - unitSize / 2 - 5, healthWidth, 2),
                new Color(20, 25, 24));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)worldX - healthWidth / 2, (int)worldY - unitSize / 2 - 5, healthFill, 2),
                new Color(114, 196, 104));
        }

        if (unit.MuzzleFlashRemaining > 0)
        {
            var flashLength = sprite.Width * 0.4f;
            var flashStart = new Vector2(
                worldX + MathF.Cos(unit.FacingRadians) * (sprite.Width * 0.35f),
                worldY + MathF.Sin(unit.FacingRadians) * (sprite.Height * 0.25f));
            var flashEnd = flashStart + new Vector2(
                MathF.Cos(unit.FacingRadians) * flashLength,
                MathF.Sin(unit.FacingRadians) * flashLength);
            DrawWorldLine(flashStart, flashEnd, new Color(255, 227, 151), 3);
        }

        if (unit.VeterancyLevel > 0)
        {
            DrawVeterancyInsignia(unit, worldX, worldY, unitSize);
        }
    }

    private void DrawStructureDamage(MapStructure structure, Rectangle bounds)
    {
        if (structure.MaxHitPoints <= 0)
        {
            return;
        }

        var healthRatio = structure.HitPoints / (float)structure.MaxHitPoints;
        if (healthRatio > 0.72f)
        {
            return;
        }

        var center = new Vector2(bounds.Center.X, bounds.Center.Y);
        DrawWorldLine(
            center + new Vector2(-bounds.Width * 0.22f, -bounds.Height * 0.2f),
            center + new Vector2(bounds.Width * 0.08f, bounds.Height * 0.08f),
            new Color(38, 35, 32, 215),
            2);
        DrawWorldLine(
            center + new Vector2(bounds.Width * 0.08f, bounds.Height * 0.08f),
            center + new Vector2(-bounds.Width * 0.05f, bounds.Height * 0.34f),
            new Color(38, 35, 32, 215),
            2);

        if (healthRatio < 0.35f && _pixel is not null && _spriteBatch is not null)
        {
            var flicker = (int)(_battle?.ElapsedSeconds * 13 ?? 0) % 3;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bounds.Center.X + flicker, bounds.Y + 2, 4, 7),
                new Color(220, 91, 39, 200));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bounds.Center.X + flicker + 1, bounds.Y - 4, 3, 5),
                new Color(72, 72, 68, 150));
        }
    }

    private void DrawVeterancyInsignia(SimUnit unit, float worldX, float worldY, int unitSize)
    {
        if (_spriteBatch is null || _pixel is null || _camera is null)
        {
            return;
        }

        var scale = Math.Max(1, (int)MathF.Ceiling(1 / _camera.Zoom));
        var span = 5 * scale;
        var centerX = worldX;
        var topY = worldY - unitSize / 2f - 3 * scale;
        var rank = unit.VeterancyLevel;
        for (var index = 0; index < rank + 1; index++)
        {
            var offsetX = (index - rank * 0.5f) * span;
            DrawWorldLine(
                new Vector2(centerX + offsetX - 2 * scale, topY),
                new Vector2(centerX + offsetX, topY + 2 * scale),
                new Color(255, 216, 112),
                scale);
            DrawWorldLine(
                new Vector2(centerX + offsetX, topY + 2 * scale),
                new Vector2(centerX + offsetX + 2 * scale, topY),
                new Color(255, 216, 112),
                scale);
        }

        if (rank == 2)
        {
            var starY = topY - 2 * scale;
            DrawWorldLine(new Vector2(centerX - scale, starY), new Vector2(centerX + scale, starY), Color.White, scale);
            DrawWorldLine(new Vector2(centerX, starY - scale), new Vector2(centerX, starY + scale), Color.White, scale);
            DrawWorldLine(new Vector2(centerX - scale, starY - scale), new Vector2(centerX + scale, starY + scale), Color.White, scale);
            DrawWorldLine(new Vector2(centerX + scale, starY - scale), new Vector2(centerX - scale, starY + scale), Color.White, scale);
        }
    }

    private void DrawBattleExplosion(BattleExplosion explosion)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        if (explosion.Age < 0.9f)
        {
            var progress = explosion.Age / 0.9f;
            var radius = (4 + (int)(progress * 24)) * explosion.Scale;
            var alpha = (byte)Math.Clamp((int)(210 * (1 - progress)), 0, 210);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)explosion.X - radius, (int)explosion.Y - radius, radius * 2, radius * 2),
                new Color(245, 104, 35, (int)alpha));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)explosion.X - radius / 2, (int)explosion.Y - radius / 2, radius, radius),
                new Color(255, 211, 105, (int)alpha));
        }
        else
        {
            var smokeAge = explosion.Age - 0.9f;
            if (smokeAge < 5.5f)
            {
                var smokeSize = 5 + (int)(smokeAge * 2.5f);
                var smokeAlpha = (byte)Math.Clamp((int)(135 * (1 - smokeAge / 5.5f)), 0, 135);
                var smokeOffset = (int)(smokeAge * 3);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(
                        (int)explosion.X - smokeSize / 2 + smokeOffset,
                        (int)explosion.Y - smokeSize - 6,
                        smokeSize,
                        smokeSize),
                    new Color(65, 69, 68, (int)smokeAlpha));
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(
                        (int)explosion.X - smokeSize / 2 - 3 - smokeOffset / 2,
                        (int)explosion.Y - smokeSize / 2 - 2,
                        smokeSize - 1,
                        smokeSize - 1),
                    new Color(83, 82, 75, (int)(smokeAlpha * 0.72f)));
            }

            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)explosion.X - 6, (int)explosion.Y - 3, 12, 6),
                new Color(54, 51, 47));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)explosion.X - 1, (int)explosion.Y - 2, 3, 2),
                new Color(193, 91, 43, 150));
        }
    }

    private void DrawWorldLine(Vector2 start, Vector2 end, Color color, int thickness)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var difference = end - start;
        var length = difference.Length();
        if (length <= 0.01f)
        {
            return;
        }

        _spriteBatch.Draw(
            _pixel,
            start,
            null,
            color,
            MathF.Atan2(difference.Y, difference.X),
            Vector2.Zero,
            new Vector2(length, thickness),
            SpriteEffects.None,
            0);
    }

    private void DrawWarRoomSidebar()
    {
        if (_spriteBatch is null || _pixel is null || _battle is null || _map is null)
        {
            return;
        }

        var panel = new Rectangle(VirtualWidth - 260, 154, 248, 210);
        var units = _battle.Units.Where(unit => !unit.IsDestroyed && !unit.IsDecoy).ToArray();
        var veterans = units.Count(unit => unit.VeterancyLevel == 1);
        var elites = units.Count(unit => unit.VeterancyLevel == 2);
        var lighting = IsNightWatch() ? "NIGHT WATCH" : "DAYLIGHT FRONT";
        var unlockedNudges = _player?.UnlockedInterventions.Count ?? 0;

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, panel, new Color(17, 22, 24, 238));
        DrawBorder(panel, GetWarRoomAccentColor(), 2);
        _spriteBatch.Draw(_pixel, new Rectangle(panel.X + 2, panel.Y + 2, panel.Width - 4, 26), new Color(45, 54, 55));
        BitmapFont.Draw(_spriteBatch, _pixel, "WAR ROOM // LIVE", panel.X + 10, panel.Y + 9, 2, GetWarRoomAccentColor());
        BitmapFont.Draw(_spriteBatch, _pixel, $"FRONT: {_map.Tiles[0].Biome.ToString().ToUpperInvariant()}", panel.X + 12, panel.Y + 43, 2, new Color(210, 221, 215));
        BitmapFont.Draw(_spriteBatch, _pixel, lighting, panel.X + 12, panel.Y + 64, 2, new Color(153, 193, 201));
        BitmapFont.Draw(_spriteBatch, _pixel, "COMMAND NET: OPEN", panel.X + 12, panel.Y + 85, 2, new Color(210, 221, 215));
        BitmapFont.Draw(_spriteBatch, _pixel, $"VETERANS: {veterans}", panel.X + 12, panel.Y + 111, 2, new Color(138, 202, 255));
        BitmapFont.Draw(_spriteBatch, _pixel, $"ELITES: {elites}", panel.X + 12, panel.Y + 135, 2, new Color(240, 198, 102));
        BitmapFont.Draw(_spriteBatch, _pixel, $"NUDGES UNLOCKED: {unlockedNudges}", panel.X + 12, panel.Y + 158, 2, new Color(210, 221, 215));
        BitmapFont.Draw(_spriteBatch, _pixel, "1-0 THEN CLICK MAP", panel.X + 12, panel.Y + 180, 2, new Color(153, 193, 201));
        _spriteBatch.End();
    }

    private void DrawBattleNewsTicker()
    {
        if (_spriteBatch is null || _pixel is null || _battle is null)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        var ticker = new Rectangle(0, height - 40, width, 40);
        var headlineIndex = (int)(_battle.ElapsedSeconds / 18) % WarCorrespondentHeadlines.Length;
        var text = $"  WAR CORRESPONDENT  //  {WarCorrespondentHeadlines[headlineIndex]}  //  ";
        const int scale = 2;
        var textWidth = text.Length * 4 * scale - scale;
        var scrollOffset = (int)(_battle.ElapsedSeconds * 72) % (textWidth + width);

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(_pixel, ticker, new Color(11, 16, 18, 245));
        _spriteBatch.Draw(_pixel, new Rectangle(0, ticker.Y, width, 2), GetWarRoomAccentColor());
        var textX = width - scrollOffset;
        BitmapFont.Draw(_spriteBatch, _pixel, text, textX, ticker.Y + 18, scale, new Color(180, 218, 182));
        BitmapFont.Draw(_spriteBatch, _pixel, text, textX + textWidth, ticker.Y + 18, scale, new Color(180, 218, 182));
        _spriteBatch.End();
    }

    private void DrawCrtOverlay()
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var width = VirtualWidth;
        var height = VirtualHeight;
        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        for (var y = 2; y < height; y += 4)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(0, y, width, 1),
                new Color(4, 8, 10, 25));
        }
        _spriteBatch.End();
    }

    private void DrawScreenTint(Color color)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, VirtualWidth, VirtualHeight),
            color);
        _spriteBatch.End();
    }

    private bool IsNightWatch()
    {
        if (_battle is null)
        {
            return false;
        }

        var cycleTime = (_battle.ElapsedSeconds + _nightCycleOffset) % 180;
        return cycleTime >= 100 && cycleTime < 170;
    }

    private void AddBattleExplosion(
        Vector2 position,
        int scale = 1,
        bool forceSound = false)
    {
        if (_battle is null)
        {
            return;
        }

        if (_battleExplosions.Count >= 128)
        {
            _battleExplosions.RemoveAt(0);
        }

        _battleExplosions.Add(new BattleExplosion(
            position.X * TileSize,
            position.Y * TileSize,
            Math.Max(1, scale)));

        if (!forceSound && _battle.ElapsedSeconds - _lastExplosionSoundTime < 0.35f)
        {
            return;
        }

        var availableVoice = _explosionAudioPool.FirstOrDefault(
            voice => voice.State != SoundState.Playing);
        if (availableVoice is not null)
        {
            availableVoice.Play();
            _lastExplosionSoundTime = _battle.ElapsedSeconds;
        }
    }

    private void UpdateBattleExplosions(float deltaSeconds)
    {
        foreach (var explosion in _battleExplosions)
        {
            explosion.Age += deltaSeconds;
        }

        _battleExplosions.RemoveAll(explosion => explosion.Age >= 20);
    }

    private static SoundEffect CreateExplosionSound()
    {
        const int sampleRate = 22050;
        const int sampleCount = sampleRate / 4;
        var random = new Random(1985);
        var samples = new short[sampleCount];
        for (var i = 0; i < samples.Length; i++)
        {
            var progress = i / (float)sampleCount;
            var envelope = (1 - progress) * (1 - progress);
            var rumble = Math.Sin(i * Math.Tau * 72 / sampleRate) * 0.55;
            var noise = random.NextDouble() * 2 - 1;
            samples[i] = (short)((rumble + noise * 0.45) * envelope * short.MaxValue * 0.42);
        }

        var buffer = new byte[samples.Length * sizeof(short)];
        Buffer.BlockCopy(samples, 0, buffer, 0, buffer.Length);
        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect CreateTerrainExplosionSound()
    {
        const int sampleRate = 22050;
        const int sampleCount = sampleRate * 4 / 5;
        var random = new Random(3701);
        var samples = new short[sampleCount];
        for (var index = 0; index < samples.Length; index++)
        {
            var time = index / (float)sampleRate;
            var progress = index / (float)sampleCount;
            var envelope = MathF.Pow(1 - progress, 2.4f);
            var pitchDrop = 64 - progress * 34;
            var lowRumble = MathF.Sin(MathF.Tau * pitchDrop * time) * 0.62f;
            var subRumble = MathF.Sin(MathF.Tau * 31 * time) * 0.42f;
            var debris = (float)(random.NextDouble() * 2 - 1) * MathF.Exp(-progress * 5) * 0.24f;
            samples[index] = (short)(Math.Clamp((lowRumble + subRumble + debris) * envelope, -1, 1) *
                                     short.MaxValue * 0.58f);
        }

        var buffer = new byte[samples.Length * sizeof(short)];
        Buffer.BlockCopy(samples, 0, buffer, 0, buffer.Length);
        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private float CalculateBattleMusicIntensity()
    {
        if (_screenMode != ScreenMode.Battle ||
            _battle is null ||
            _battle.Status != BattleStatus.Running)
        {
            return 0;
        }

        var recentExplosions = _battleExplosions.Count(explosion => explosion.Age < 3.5f);
        var battleProgress = _battle.Progress * 0.42f;
        var firefight = Math.Clamp(recentExplosions / 8f, 0, 1) * 0.36f;
        var liveWagerSurge = _liveWagerRemaining > 0 ? 0.14f : 0;
        return Math.Clamp(0.08f + battleProgress + firefight + liveWagerSurge, 0, 1);
    }

    private void UpdateTerrainDestructionAudio()
    {
        if (_battle is null)
        {
            return;
        }

        var crateredTiles = _battle.Map.CrateredTileCount;
        if (crateredTiles <= _lastCrateredTileCount)
        {
            return;
        }

        _lastCrateredTileCount = crateredTiles;
        if (_battle.ElapsedSeconds - _lastTerrainExplosionSoundTime < 0.45f)
        {
            return;
        }

        var availableVoice = _terrainExplosionAudioPool.FirstOrDefault(
            voice => voice.State != SoundState.Playing);
        if (availableVoice is not null)
        {
            availableVoice.Play();
            _lastTerrainExplosionSoundTime = _battle.ElapsedSeconds;
        }
    }

    private Point ScaleMousePosition(Point position)
    {
        var clientBounds = Window.ClientBounds;
        var viewport = GraphicsDevice.Viewport;
        if (clientBounds.Width <= 0 || clientBounds.Height <= 0)
        {
            return position;
        }

        var presentationBounds = GetPresentationBounds(viewport.Width, viewport.Height);
        if (presentationBounds.Width <= 0 || presentationBounds.Height <= 0)
        {
            return position;
        }

        var viewportX = position.X * viewport.Width / (float)clientBounds.Width;
        var viewportY = position.Y * viewport.Height / (float)clientBounds.Height;
        return new Point(
            (int)MathF.Round((viewportX - presentationBounds.X) * VirtualWidth /
                             (float)presentationBounds.Width),
            (int)MathF.Round((viewportY - presentationBounds.Y) * VirtualHeight /
                             (float)presentationBounds.Height));
    }

    private static bool MenuButtonContains(Point point, Rectangle bounds) =>
        bounds.Contains(point);

    private LiveOddsSnapshot CalculateLiveOdds()
    {
        if (_battle is null)
        {
            return new LiveOddsSnapshot(0.5f, 2.0f, 2.0f);
        }

        var battleStats = _battle.GetAnalyticsSnapshot();
        var alliedValue = battleStats.AlliedUnitValueRemaining;
        var pactValue = battleStats.PactUnitValueRemaining;
        var unitRatio = alliedValue + pactValue == 0
            ? 0.5f
            : alliedValue / (float)(alliedValue + pactValue);

        var alliedStructures = _battle.Map.Structures
            .Where(structure => structure.Faction == Faction.Allied && !structure.IsDestroyed)
            .ToArray();
        var pactStructures = _battle.Map.Structures
            .Where(structure => structure.Faction == Faction.Pact && !structure.IsDestroyed)
            .ToArray();
        var alliedBaseHealth = alliedStructures.Sum(structure => (float)structure.HitPoints);
        var pactBaseHealth = pactStructures.Sum(structure => (float)structure.HitPoints);
        var baseRatio = alliedBaseHealth + pactBaseHealth == 0
            ? 0.5f
            : alliedBaseHealth / (alliedBaseHealth + pactBaseHealth);

        var alliedAliveCount = battleStats.AlliedGroundCellsHeld;
        var pactAliveCount = battleStats.PactGroundCellsHeld;
        var mapControl = alliedAliveCount + pactAliveCount == 0
            ? 0.5f
            : alliedAliveCount / (float)(alliedAliveCount + pactAliveCount);

        return _liveOddsCalculator.Calculate(unitRatio, baseRatio, mapControl);
    }

    private void DrawProjectile(float startX, float startY, float endX, float endY)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        var start = new Vector2(startX, startY);
        var end = new Vector2(endX, endY);
        var difference = end - start;
        var distance = difference.Length();
        if (distance <= 0.01f)
        {
            return;
        }

        _spriteBatch.Draw(
            _pixel,
            start,
            null,
            new Color(255, 143, 58, 105),
            (float)Math.Atan2(difference.Y, difference.X),
            Vector2.Zero,
            new Vector2(distance, 6.0f),
            SpriteEffects.None,
            0);
        _spriteBatch.Draw(
            _pixel,
            start,
            null,
            new Color(255, 214, 120),
            (float)Math.Atan2(difference.Y, difference.X),
            Vector2.Zero,
            new Vector2(distance, 1.5f),
            SpriteEffects.None,
            0);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_sceneRenderTarget is not null)
            {
                GraphicsDevice.DeviceReset -= HandleGraphicsDeviceReset;
                _sceneRenderTarget.Dispose();
            }

            _terrainTexture?.Dispose();
            _minimapTexture?.Dispose();
            _pixel?.Dispose();
            _spriteBatch?.Dispose();
            _sprites?.Dispose();
            foreach (var voice in _explosionAudioPool)
            {
                voice.Dispose();
            }
            foreach (var voice in _terrainExplosionAudioPool)
            {
                voice.Dispose();
            }

            _warScore?.Dispose();
            _explosionSound?.Dispose();
            _terrainExplosionSound?.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class BattleExplosion(float x, float y, int scale = 1)
    {
        public float X { get; } = x;
        public float Y { get; } = y;
        public int Scale { get; } = scale;
        public float Age { get; set; }
    }

    private void RefreshTerrainTexture(BattleMap map)
    {
        const int pixelsPerTile = 4;
        var textureWidth = map.Width * pixelsPerTile;
        var textureHeight = map.Height * pixelsPerTile;
        if (_terrainTexture is null ||
            _terrainTexture.Width != textureWidth ||
            _terrainTexture.Height != textureHeight)
        {
            _terrainTexture?.Dispose();
            _terrainTexture = new Texture2D(GraphicsDevice, textureWidth, textureHeight);
            _terrainPixels = new Color[textureWidth * textureHeight];
        }

        var pixels = _terrainPixels!;
        var alliedCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Allied);
        var pactCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Pact);
        for (var y = 0; y < map.Height; y++)
        {
            for (var x = 0; x < map.Width; x++)
            {
                var tile = map[x, y];
                var alliedTerritory = IsAlliedTerritory(x, y, alliedCommandCenter, pactCommandCenter);
                var verticalRoad = x % 64 < 2 ||
                                   Math.Abs(x - map.Width / 2) <= 2 ||
                                   Math.Abs(x - map.Width / 4) <= 1 ||
                                   Math.Abs(x - map.Width * 3 / 4) <= 1;
                var horizontalRoad = y % 64 < 2 ||
                                     Math.Abs(y - map.Height / 2) <= 2 ||
                                     Math.Abs(y - map.Height / 4) <= 1 ||
                                     Math.Abs(y - map.Height * 3 / 4) <= 1;
                var tileColor = GetBiomeColor(tile.Biome);
                var noise = (x * 17 + y * 31 + x * y % 13) % 9 - 4;
                for (var localY = 0; localY < pixelsPerTile; localY++)
                {
                    for (var localX = 0; localX < pixelsPerTile; localX++)
                    {
                        var color = tileColor;
                        if (tile.IsRoad)
                        {
                            color = verticalRoad && horizontalRoad
                                ? new Color(73, 75, 74)
                                : new Color(58, 61, 61);
                            var laneMark = verticalRoad && !horizontalRoad
                                ? localX == 1 && y % 3 != 1
                                : horizontalRoad && !verticalRoad && localY == 1 && x % 3 != 1;
                            if (laneMark)
                            {
                                color = new Color(164, 151, 94);
                            }
                        }
                        else if (tile.IsCratered)
                        {
                            color = (localX + localY is 0 or 6)
                                ? new Color(42, 42, 39)
                                : new Color(61, 55, 48);
                        }
                        else
                        {
                            var localNoise = noise + (localX + localY) % 3 - 1;
                            color = new Color(
                                Math.Clamp(color.R + localNoise, 0, 255),
                                Math.Clamp(color.G + localNoise, 0, 255),
                                Math.Clamp(color.B + localNoise, 0, 255));
                            if (tile.IsBurning && (localX + localY + y) % 3 == 0)
                            {
                                color = new Color(220, 100 + localNoise * 2, 35);
                            }
                        }

                        if (!tile.IsBurning && alliedCommandCenter is not null && pactCommandCenter is not null)
                        {
                            color = ApplyTerritoryTint(color, alliedTerritory);
                        }

                        var pixelX = x * pixelsPerTile + localX;
                        var pixelY = y * pixelsPerTile + localY;
                        pixels[pixelY * textureWidth + pixelX] = color;
                    }
                }
            }
        }

        _terrainTexture.SetData(pixels);
        _terrainTextureMap = map;
    }

    private void RefreshMinimapTexture(BattleMap map)
    {
        const int size = 128;
        if (_minimapTexture is null)
        {
            _minimapTexture = new Texture2D(GraphicsDevice, size, size);
            _minimapPixels = new Color[size * size];
        }

        var pixels = _minimapPixels!;
        var alliedCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Allied);
        var pactCommandCenter = map.Structures.FirstOrDefault(
            structure => structure.IsCommandCenter && structure.Faction == Faction.Pact);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var tile = map[x * map.Width / size, y * map.Height / size];
                var color = tile.IsRoad
                    ? new Color(51, 56, 59)
                    : tile.IsCratered
                        ? new Color(43, 39, 35)
                        : GetBiomeColor(tile.Biome);
                if (alliedCommandCenter is not null && pactCommandCenter is not null)
                {
                    color = ApplyTerritoryTint(
                        color,
                        IsAlliedTerritory(
                            x * map.Width / size,
                            y * map.Height / size,
                            alliedCommandCenter,
                            pactCommandCenter));
                }

                pixels[y * size + x] = color;
            }
        }

        foreach (var structure in map.Structures)
        {
            var color = structure.IsDestroyed
                ? new Color(50, 48, 43)
                : structure.Faction switch
                {
                    Faction.Allied => new Color(166, 211, 245),
                    Faction.Pact => new Color(128, 62, 75),
                    _ => new Color(204, 189, 145)
                };
            var left = Math.Clamp(structure.X * size / map.Width, 0, size - 1);
            var top = Math.Clamp(structure.Y * size / map.Height, 0, size - 1);
            var right = Math.Clamp((structure.X + structure.Width) * size / map.Width, left + 1, size);
            var bottom = Math.Clamp((structure.Y + structure.Height) * size / map.Height, top + 1, size);
            for (var y = top; y < bottom; y++)
            {
                for (var x = left; x < right; x++)
                {
                    pixels[y * size + x] = color;
                }
            }
        }

        if (_battle is not null)
        {
            foreach (var unit in _battle.Units)
            {
                if (unit.IsDestroyed || unit.IsDecoy)
                {
                    continue;
                }

                var x = Math.Clamp((int)(unit.X / map.Width * size), 0, size - 1);
                var y = Math.Clamp((int)(unit.Y / map.Height * size), 0, size - 1);
                pixels[y * size + x] = unit.Faction == Faction.Allied
                    ? new Color(205, 231, 250)
                    : new Color(151, 83, 91);
            }
        }

        _minimapTexture.SetData(pixels);
        _minimapTextureMap = map;
    }

    private Rectangle MinimapBounds() =>
        new(VirtualWidth - 140, 12, 128, 128);

    private static Color GetBiomeColor(BiomeType biome) => biome switch
    {
        BiomeType.Urban => new Color(91, 98, 99),
        BiomeType.Space => new Color(70, 79, 91),
        BiomeType.Forest => new Color(45, 93, 56),
        BiomeType.Commercial => new Color(131, 109, 77),
        BiomeType.Suburban => new Color(76, 119, 68),
        _ => Color.Gray
    };

    private static bool IsAlliedTerritory(
        int tileX,
        int tileY,
        MapStructure? alliedCommandCenter,
        MapStructure? pactCommandCenter)
    {
        if (alliedCommandCenter is null || pactCommandCenter is null)
        {
            return true;
        }

        var alliedX = alliedCommandCenter.X + alliedCommandCenter.Width / 2f;
        var alliedY = alliedCommandCenter.Y + alliedCommandCenter.Height / 2f;
        var pactX = pactCommandCenter.X + pactCommandCenter.Width / 2f;
        var pactY = pactCommandCenter.Y + pactCommandCenter.Height / 2f;
        var tileCenterX = tileX + 0.5f;
        var tileCenterY = tileY + 0.5f;
        var alliedDeltaX = tileCenterX - alliedX;
        var alliedDeltaY = tileCenterY - alliedY;
        var pactDeltaX = tileCenterX - pactX;
        var pactDeltaY = tileCenterY - pactY;
        var alliedDistance = alliedDeltaX * alliedDeltaX + alliedDeltaY * alliedDeltaY;
        var pactDistance = pactDeltaX * pactDeltaX + pactDeltaY * pactDeltaY;
        return alliedDistance <= pactDistance;
    }

    private static Color ApplyTerritoryTint(Color color, bool alliedTerritory)
    {
        var tint = alliedTerritory ? new Color(155, 195, 230) : new Color(145, 73, 83);
        const int sourceWeight = 3;
        const int tintWeight = 1;
        const int totalWeight = sourceWeight + tintWeight;
        return new Color(
            (color.R * sourceWeight + tint.R * tintWeight) / totalWeight,
            (color.G * sourceWeight + tint.G * tintWeight) / totalWeight,
            (color.B * sourceWeight + tint.B * tintWeight) / totalWeight);
    }
}
