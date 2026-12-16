using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace WarSimBettor.Game.Camera;

public sealed class Camera2D
{
    private float _zoom = 1.0f;
    private float _minimumZoom = 0.05f;
    private bool _middleMousePressed;
    private bool _leftMousePressed;
    private Point _previousMousePosition;
    private float _worldLeft;
    private float _worldTop;
    private float _worldRight = float.MaxValue;
    private float _worldBottom = float.MaxValue;

    public Vector2 Position { get; private set; }
    public float Zoom
    {
        get => _zoom;
        private set => _zoom = Math.Clamp(value, _minimumZoom, 2.5f);
    }

    public Camera2D(int viewportWidth, int viewportHeight)
    {
        Position = new Vector2(viewportWidth * 0.5f, viewportHeight * 0.5f);
    }

    public Matrix GetTransform(int viewportWidth, int viewportHeight)
    {
        return
            Matrix.CreateTranslation(-Position.X, -Position.Y, 0) *
            Matrix.CreateScale(Zoom, Zoom, 1) *
            Matrix.CreateTranslation(viewportWidth * 0.5f, viewportHeight * 0.5f, 0);
    }

    public void CenterOnWorld(
        Vector2 worldPosition,
        float worldWidth,
        float worldHeight,
        int viewportWidth,
        int viewportHeight)
    {
        Position = worldPosition;
        _worldLeft = worldPosition.X - worldWidth * 0.5f;
        _worldTop = worldPosition.Y - worldHeight * 0.5f;
        _worldRight = worldPosition.X + worldWidth * 0.5f;
        _worldBottom = worldPosition.Y + worldHeight * 0.5f;
        _minimumZoom = Math.Min(
            viewportWidth / worldWidth,
            viewportHeight / worldHeight);
        Zoom = _minimumZoom;
    }

    public void Update(GameTime gameTime, int viewportWidth, int viewportHeight, Point mousePosition)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var panSpeed = 900.0f / Zoom * (float)gameTime.ElapsedGameTime.TotalSeconds;

        var pan = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up)) pan.Y -= 1;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down)) pan.Y += 1;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) pan.X -= 1;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) pan.X += 1;

        if (pan != Vector2.Zero)
        {
            pan.Normalize();
            Position += pan * panSpeed;
        }

        if (mouse.MiddleButton == ButtonState.Pressed)
        {
            if (_middleMousePressed)
            {
                var delta = new Vector2(
                    mousePosition.X - _previousMousePosition.X,
                    mousePosition.Y - _previousMousePosition.Y);
                Position -= delta / Zoom;
            }

            _middleMousePressed = true;
            _previousMousePosition = mousePosition;
        }
        else
        {
            _middleMousePressed = false;
        }

        if (mouse.LeftButton == ButtonState.Pressed)
        {
            if (_leftMousePressed)
            {
                var delta = new Vector2(
                    mousePosition.X - _previousMousePosition.X,
                    mousePosition.Y - _previousMousePosition.Y);
                Position -= delta / Zoom;
            }

            _leftMousePressed = true;
            _previousMousePosition = mousePosition;
        }
        else
        {
            _leftMousePressed = false;
        }

        ConstrainPosition(viewportWidth, viewportHeight);
    }

    private void ConstrainPosition(int viewportWidth, int viewportHeight)
    {
        var visibleWorldWidth = viewportWidth / Zoom;
        var visibleWorldHeight = viewportHeight / Zoom;

        var minX = _worldLeft + visibleWorldWidth * 0.5f;
        var maxX = _worldRight - visibleWorldWidth * 0.5f;
        var minY = _worldTop + visibleWorldHeight * 0.5f;
        var maxY = _worldBottom - visibleWorldHeight * 0.5f;

        if (visibleWorldWidth >= _worldRight - _worldLeft)
        {
            Position = new Vector2(
                (_worldLeft + _worldRight) * 0.5f,
                Position.Y);
        }
        else
        {
            Position = new Vector2(
                Math.Clamp(Position.X, minX, maxX),
                Position.Y);
        }

        if (visibleWorldHeight >= _worldBottom - _worldTop)
        {
            Position = new Vector2(
                Position.X,
                (_worldTop + _worldBottom) * 0.5f);
        }
        else
        {
            Position = new Vector2(
                Position.X,
                Math.Clamp(Position.Y, minY, maxY));
        }
    }

    public void ApplyZoom(float delta, Vector2 mousePosition, int viewportWidth, int viewportHeight)
    {
        var mouseBefore = ScreenToWorld(mousePosition, viewportWidth, viewportHeight);
        Zoom = Zoom + delta;
        var mouseAfter = ScreenToWorld(mousePosition, viewportWidth, viewportHeight);
        Position += mouseBefore - mouseAfter;
        ConstrainPosition(viewportWidth, viewportHeight);
    }

    public Vector2 ScreenToWorld(Vector2 screenPosition, int viewportWidth, int viewportHeight)
    {
        var inverse = Matrix.Invert(GetTransform(viewportWidth, viewportHeight));
        return Vector2.Transform(screenPosition, inverse);
    }
}
