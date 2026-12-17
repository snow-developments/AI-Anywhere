namespace Anywhere.Controls;

public enum Glyph {
  None,
  Plus,
  ArrowUp,
  Stop,
  Gear,
  History,
  Terminal,
  Folder,
  ChevronDown,
  Archive,
  Document,
  CheckSquare,
  GitBranch,
  Play,
}

/// <summary>Stroked 16px icons, drawn with Direct2D lines around a center point.</summary>
public static class Glyphs {
  public static void Draw(D2DCanvas canvas, Glyph glyph, PointF c, Color ink, float stroke = 1.5f) {
    switch (glyph) {
      case Glyph.Plus:
        canvas.Line(new PointF(c.X - 6, c.Y), new PointF(c.X + 6, c.Y), ink, stroke, round: true);
        canvas.Line(new PointF(c.X, c.Y - 6), new PointF(c.X, c.Y + 6), ink, stroke, round: true);
        break;
      case Glyph.ArrowUp:
        canvas.Line(new PointF(c.X, c.Y + 6), new PointF(c.X, c.Y - 6), ink, 2f, round: true);
        canvas.Polyline([new PointF(c.X - 5, c.Y - 1), new PointF(c.X, c.Y - 6), new PointF(c.X + 5, c.Y - 1)], ink, 2f);
        break;
      case Glyph.Stop:
        canvas.FillRoundRect(new RectangleF(c.X - 5, c.Y - 5, 10, 10), 2, ink);
        break;
      case Glyph.Gear:
        canvas.StrokeEllipse(c, 2.8f, ink, stroke);
        canvas.StrokeEllipse(c, 5.8f, ink, stroke);
        for (var i = 0; i < 8; i++) {
          var angle = i * MathF.PI / 4;
          var dir = new PointF(MathF.Cos(angle), MathF.Sin(angle));
          canvas.Line(new PointF(c.X + (dir.X * 6.5f), c.Y + (dir.Y * 6.5f)), new PointF(c.X + (dir.X * 8f), c.Y + (dir.Y * 8f)), ink, 2f, round: true);
        }
        break;
      case Glyph.History:
        canvas.StrokeEllipse(c, 7f, ink, stroke);
        canvas.Polyline([new PointF(c.X, c.Y - 4), new PointF(c.X, c.Y), new PointF(c.X + 3, c.Y + 2)], ink, stroke);
        break;
      case Glyph.Terminal:
        canvas.StrokeRoundRect(new RectangleF(c.X - 8, c.Y - 6.5f, 16, 13), 2.5f, ink, 1.2f);
        canvas.Polyline([new PointF(c.X - 4, c.Y - 2.5f), new PointF(c.X - 1, c.Y), new PointF(c.X - 4, c.Y + 2.5f)], ink, 1.3f);
        canvas.Line(new PointF(c.X + 1, c.Y + 2.5f), new PointF(c.X + 5, c.Y + 2.5f), ink, 1.3f, round: true);
        break;
      case Glyph.Folder:
        canvas.Polyline([
          new PointF(c.X - 7, c.Y - 4.5f), new PointF(c.X - 2.5f, c.Y - 4.5f), new PointF(c.X - 0.5f, c.Y - 2.5f),
          new PointF(c.X + 7, c.Y - 2.5f), new PointF(c.X + 7, c.Y + 5), new PointF(c.X - 7, c.Y + 5), new PointF(c.X - 7, c.Y - 4.5f),
        ], ink, 1.3f);
        break;
      case Glyph.Archive:
        canvas.StrokeRoundRect(new RectangleF(c.X - 7, c.Y - 6, 14, 3.5f), 1.2f, ink, 1.3f);
        canvas.Polyline([new PointF(c.X - 5.5f, c.Y - 2.5f), new PointF(c.X - 5.5f, c.Y + 6), new PointF(c.X + 5.5f, c.Y + 6), new PointF(c.X + 5.5f, c.Y - 2.5f)], ink, 1.3f);
        canvas.Line(new PointF(c.X - 2, c.Y + 0.5f), new PointF(c.X + 2, c.Y + 0.5f), ink, 1.3f, round: true);
        break;
      case Glyph.ChevronDown:
        canvas.Polyline([new PointF(c.X - 3.5f, c.Y - 1.5f), new PointF(c.X, c.Y + 2f), new PointF(c.X + 3.5f, c.Y - 1.5f)], ink, 1.4f);
        break;
      case Glyph.Document:
        canvas.StrokeRoundRect(new RectangleF(c.X - 6.5f, c.Y - 6.5f, 13, 13), 2.5f, ink, 1.3f);
        canvas.Line(new PointF(c.X - 3.2f, c.Y - 1.8f), new PointF(c.X + 3.2f, c.Y - 1.8f), ink, 1.3f, round: true);
        canvas.Line(new PointF(c.X - 3.2f, c.Y + 1.6f), new PointF(c.X + 1.0f, c.Y + 1.6f), ink, 1.3f, round: true);
        break;
      case Glyph.CheckSquare:
        canvas.StrokeRoundRect(new RectangleF(c.X - 6.5f, c.Y - 6.5f, 13, 13), 2.5f, ink, 1.3f);
        canvas.Polyline([new PointF(c.X - 3.0f, c.Y + 0.2f), new PointF(c.X - 0.8f, c.Y + 2.4f), new PointF(c.X + 3.2f, c.Y - 2.0f)], ink, 1.4f);
        break;
      case Glyph.GitBranch:
        canvas.StrokeEllipse(new PointF(c.X - 3.2f, c.Y - 4.3f), 1.7f, ink, 1.3f);
        canvas.StrokeEllipse(new PointF(c.X - 3.2f, c.Y + 4.3f), 1.7f, ink, 1.3f);
        canvas.Line(new PointF(c.X - 3.2f, c.Y - 2.6f), new PointF(c.X - 3.2f, c.Y + 2.6f), ink, 1.3f, round: true);
        canvas.StrokeEllipse(new PointF(c.X + 3.4f, c.Y - 1.8f), 1.7f, ink, 1.3f);
        canvas.Polyline([
          new PointF(c.X + 3.4f, c.Y - 0.1f),
          new PointF(c.X + 3.1f, c.Y + 1.0f),
          new PointF(c.X + 1.8f, c.Y + 1.8f),
          new PointF(c.X - 0.2f, c.Y + 2.0f),
          new PointF(c.X - 3.2f, c.Y + 2.0f),
        ], ink, 1.3f);
        break;
      case Glyph.Play:
        canvas.Polyline([
          new PointF(c.X - 3.8f, c.Y - 5.2f),
          new PointF(c.X + 4.8f, c.Y),
          new PointF(c.X - 3.8f, c.Y + 5.2f),
          new PointF(c.X - 3.8f, c.Y - 5.2f),
        ], ink, 1.3f);
        break;
    }
  }
}
