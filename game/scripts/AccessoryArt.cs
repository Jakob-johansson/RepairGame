using Godot;
using RepairGame.Core.Accessories;

/// <summary>What the accessories look like: big on the website and the price list, small on the shelf in the shop.</summary>
public static class AccessoryArt
{
    /// <summary>In the middle of 64x64.</summary>
    public static void Draw(PixelCanvas canvas, Accessory type)
    {
        switch (type)
        {
            case Accessory.Case:
                canvas.Box(16, 4, 32, 56, "#c8583e").Rect(20, 8, 24, 48, "#e07a58").Box(22, 10, 10, 10, "#2c2a3a");
                break;
            case Accessory.ScreenGuard:
                canvas.Box(14, 8, 30, 50, "#8ab8d0").Rect(18, 12, 22, 42, "#c4e4f0");
                canvas.Rect(20, 14, 2, 20, "#ffffff").Rect(24, 14, 2, 12, "#ffffff").Box(38, 4, 12, 10, "#e0a848");
                break;
            case Accessory.Cable:
                canvas.Ellipse(32, 34, 24, 22, new Color("#2c2a3a")).Ellipse(32, 34, 18, 16, new Color("#f2eefc"));
                canvas.Ellipse(32, 34, 16, 14, new Color("#2c2a3a")).Ellipse(32, 34, 10, 8, new Color("#f2eefc"));
                canvas.Box(4, 42, 12, 18, "#77719a").Rect(8, 38, 4, 4, "#c4c1da").Box(48, 4, 12, 18, "#77719a").Rect(52, 22, 4, 4, "#c4c1da");
                break;
            case Accessory.PowerBank:
                canvas.Box(12, 6, 40, 54, "#4a4476").Rect(16, 10, 32, 4, "#77719a").Rect(24, 6, 16, 2, "#c4c1da");
                for (var i = 0; i < 4; i++)
                    canvas.Rect(20 + i * 6, 50, 4, 4, i < 3 ? "#8df0a8" : "#2c2a3a");
                canvas.Rect(32, 20, 4, 10, "#e0a848").Rect(26, 28, 10, 4, "#e0a848").Rect(26, 32, 4, 10, "#e0a848");
                break;
            case Accessory.Sleeve:
                canvas.Box(4, 12, 56, 42, "#5f7a8c").Rect(8, 16, 48, 2, "#8aa6b8").Rect(8, 24, 48, 2, "#2c2a3a");
                canvas.Rect(44, 22, 6, 6, "#e0a848").Rect(46, 28, 2, 6, "#e0a848").Rect(12, 42, 14, 6, "#c8583e");
                break;
            case Accessory.Mouse:
                canvas.Rect(30, 2, 4, 14, "#2c2a3a").Box(18, 14, 28, 44, "#77719a").Rect(22, 18, 8, 14, "#9a94bc");
                canvas.Rect(31, 16, 2, 18, "#2c2a3a").Rect(20, 34, 24, 2, "#2c2a3a").Rect(29, 20, 6, 8, "#e0a848");
                break;
            case Accessory.Controller:
                canvas.Box(4, 26, 18, 28, "#8a4640").Box(42, 26, 18, 28, "#8a4640").Box(4, 16, 56, 26, "#a85a50").Rect(8, 18, 48, 2, "#d08a78");
                canvas.Blob(18, 30, 8, 8, "#2c2a3a").Rect(14, 26, 4, 2, "#9a94bc").Rect(29, 22, 6, 4, "#ffa04c").Rect(31, 4, 2, 12, "#2c2a3a");
                canvas.Rect(46, 22, 4, 4, "#e0a848").Rect(46, 34, 4, 4, "#7ad0c0").Rect(40, 28, 4, 4, "#e8e0f0").Rect(52, 28, 4, 4, "#ffa04c");
                break;
            case Accessory.Strap:
                canvas.Box(12, 2, 16, 36, "#c8583e").Rect(16, 6, 2, 28, "#e8a080").Rect(18, 34, 4, 2, "#2c2a3a").Rect(18, 28, 4, 2, "#2c2a3a").Rect(18, 22, 4, 2, "#2c2a3a");
                canvas.Box(36, 22, 16, 36, "#c8583e").Rect(40, 26, 2, 24, "#e8a080").Box(34, 50, 20, 12, "#e0a848").Rect(38, 54, 12, 4, "#2c2a3a");
                break;
            case Accessory.UsbStick:
                canvas.Box(22, 4, 20, 20, "#c4c1da").Rect(26, 10, 4, 6, "#2c2a3a").Rect(34, 10, 4, 6, "#2c2a3a");
                canvas.Box(16, 22, 32, 38, "#c8583e").Rect(20, 26, 4, 30, "#e8a080").Rect(28, 32, 12, 14, "#f3e8d6").Rect(30, 36, 8, 2, "#a08878").Rect(30, 40, 6, 2, "#a08878").Rect(30, 52, 6, 4, "#8df0a8");
                break;
        }
    }

    /// <summary>Stands on a shelf at y, with its left edge at x. At most 20 wide and 26 high.</summary>
    public static void DrawSmall(PixelCanvas canvas, Accessory type, float x, float y)
    {
        switch (type)
        {
            case Accessory.Case:
                canvas.Box(x, y - 24, 14, 24, "#c8583e").Rect(x + 4, y - 20, 4, 4, "#2c2a3a").Rect(x + 4, y - 8, 6, 2, "#e8a080");
                break;
            case Accessory.ScreenGuard:
                canvas.Box(x, y - 24, 14, 24, "#8ab8d0").Rect(x + 4, y - 20, 6, 14, "#d8f0f8").Rect(x + 8, y - 8, 4, 4, "#e0a848");
                break;
            case Accessory.Cable:
                canvas.Ellipse(x + 9, y - 10, 9, 9, new Color("#2c2a3a")).Ellipse(x + 9, y - 10, 7, 7, new Color("#f2eefc"))
                    .Ellipse(x + 9, y - 10, 4, 4, new Color("#2c2a3a")).Rect(x + 6, y - 24, 6, 8, "#77719a");
                break;
            case Accessory.PowerBank:
                canvas.Box(x, y - 22, 14, 22, "#5a5290").Rect(x + 6, y - 16, 2, 8, "#ffc870").Rect(x + 4, y - 4, 6, 2, "#8df0a8");
                break;
            case Accessory.Sleeve:
                canvas.Box(x, y - 18, 20, 18, "#5f8a9c").Rect(x + 2, y - 12, 16, 2, "#2c3a4a").Rect(x + 14, y - 12, 2, 4, "#e0a848");
                break;
            case Accessory.Mouse:
                canvas.Box(x, y - 18, 14, 18, "#8f89b0").Rect(x + 6, y - 16, 2, 6, "#2c2a3a").Rect(x + 6, y - 24, 2, 6, "#2c2a3a");
                break;
            case Accessory.Controller:
                canvas.Box(x, y - 10, 6, 10, "#8a4640").Box(x + 12, y - 10, 6, 10, "#8a4640").Box(x, y - 16, 18, 12, "#a85a50")
                    .Rect(x + 4, y - 12, 4, 4, "#2c2a3a").Rect(x + 12, y - 12, 2, 4, "#ffc870").Rect(x + 8, y - 22, 2, 6, "#2c2a3a");
                break;
            case Accessory.Strap:
                canvas.Box(x + 1, y - 24, 6, 24, "#c8583e").Box(x + 9, y - 20, 6, 20, "#c8583e").Rect(x + 3, y - 20, 2, 2, "#2c2a3a").Rect(x + 3, y - 16, 2, 2, "#2c2a3a").Rect(x + 9, y - 22, 6, 4, "#e0a848");
                break;
        }
    }
}
