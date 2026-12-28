using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("麦克风美声")]
[assembly: AssemblyDescription("实时麦克风音色转换：参考录音克隆目标音色，耳返 + 虚拟麦克风")]
[assembly: AssemblyProduct("麦克风美声")]
[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyFileVersion("3.0.0.0")]
[assembly: AssemblyVersion("3.0.0.0")]
namespace MicBeauty;

public class ThemeDef
{
	public string Name = "";

	public string Effect = "none";

	public bool Dark;

	public bool Animated;

	public Color BgTop;

	public Color BgMid;

	public Color BgBottom;

	public Color Card;

	public int CardAlpha = 235;

	public Color CardBorder;

	public Color Accent;

	public Color Accent2;

	public Color Text;

	public Color SubText;

	public Color TitleText;

	public Color InputBack;

	public Color InputText;

	public Color BtnBack;

	public Color BtnText;

	public Color PrimaryFrom;

	public Color PrimaryTo;

	public Color PrimaryText;
}
public static class Themes
{
	public static ThemeDef[] All;

	public static ThemeDef Cur;

	public static event EventHandler Changed;

	private static Color C(int r, int g, int b)
	{
		return Color.FromArgb(r, g, b);
	}

	static Themes()
	{
		ThemeDef themeDef = new ThemeDef
		{
			Name = "经典浅色",
			Effect = "none",
			Dark = false,
			Animated = false,
			BgTop = C(250, 251, 253),
			BgMid = C(243, 246, 251),
			BgBottom = C(230, 236, 246),
			Card = C(255, 255, 255),
			CardAlpha = 240,
			CardBorder = C(203, 213, 225),
			Accent = C(37, 99, 235),
			Accent2 = C(14, 165, 233),
			Text = C(30, 41, 59),
			SubText = C(100, 116, 139),
			TitleText = C(15, 23, 42),
			InputBack = C(255, 255, 255),
			InputText = C(15, 23, 42),
			BtnBack = C(241, 245, 249),
			BtnText = C(30, 41, 59),
			PrimaryFrom = C(37, 99, 235),
			PrimaryTo = C(29, 78, 216),
			PrimaryText = C(255, 255, 255)
		};
		ThemeDef themeDef2 = new ThemeDef
		{
			Name = "赛博霓虹",
			Effect = "none",
			Dark = true,
			Animated = false,
			BgTop = C(8, 6, 26),
			BgMid = C(20, 9, 50),
			BgBottom = C(3, 3, 14),
			Card = C(12, 15, 40),
			CardAlpha = 205,
			CardBorder = C(0, 240, 255),
			Accent = C(0, 245, 255),
			Accent2 = C(255, 46, 196),
			Text = C(224, 247, 255),
			SubText = C(130, 172, 214),
			TitleText = C(196, 250, 255),
			InputBack = C(8, 12, 30),
			InputText = C(230, 250, 255),
			BtnBack = C(20, 26, 56),
			BtnText = C(190, 240, 255),
			PrimaryFrom = C(0, 132, 255),
			PrimaryTo = C(200, 40, 255),
			PrimaryText = C(255, 255, 255)
		};
		ThemeDef themeDef3 = new ThemeDef
		{
			Name = "星海流光",
			Effect = "none",
			Dark = true,
			Animated = false,
			BgTop = C(4, 6, 22),
			BgMid = C(14, 14, 48),
			BgBottom = C(2, 3, 12),
			Card = C(12, 16, 42),
			CardAlpha = 190,
			CardBorder = C(120, 160, 255),
			Accent = C(140, 180, 255),
			Accent2 = C(200, 140, 255),
			Text = C(225, 232, 255),
			SubText = C(142, 158, 205),
			TitleText = C(220, 232, 255),
			InputBack = C(8, 10, 28),
			InputText = C(230, 235, 255),
			BtnBack = C(22, 26, 60),
			BtnText = C(200, 215, 255),
			PrimaryFrom = C(60, 110, 255),
			PrimaryTo = C(160, 90, 255),
			PrimaryText = C(255, 255, 255)
		};
		ThemeDef themeDef4 = new ThemeDef
		{
			Name = "极光幻境",
			Effect = "none",
			Dark = true,
			Animated = false,
			BgTop = C(4, 14, 22),
			BgMid = C(8, 30, 38),
			BgBottom = C(3, 10, 16),
			Card = C(8, 24, 32),
			CardAlpha = 190,
			CardBorder = C(80, 250, 200),
			Accent = C(90, 255, 200),
			Accent2 = C(130, 120, 255),
			Text = C(220, 245, 240),
			SubText = C(130, 172, 172),
			TitleText = C(190, 255, 230),
			InputBack = C(6, 20, 26),
			InputText = C(225, 250, 245),
			BtnBack = C(14, 38, 44),
			BtnText = C(190, 245, 235),
			PrimaryFrom = C(30, 200, 160),
			PrimaryTo = C(70, 120, 255),
			PrimaryText = C(255, 255, 255)
		};
		ThemeDef themeDef5 = new ThemeDef
		{
			Name = "熔岩核心",
			Effect = "none",
			Dark = true,
			Animated = false,
			BgTop = C(12, 4, 4),
			BgMid = C(32, 9, 6),
			BgBottom = C(6, 2, 2),
			Card = C(28, 11, 9),
			CardAlpha = 205,
			CardBorder = C(255, 120, 45),
			Accent = C(255, 150, 45),
			Accent2 = C(255, 64, 24),
			Text = C(255, 232, 214),
			SubText = C(192, 142, 122),
			TitleText = C(255, 214, 170),
			InputBack = C(20, 8, 6),
			InputText = C(255, 236, 220),
			BtnBack = C(44, 18, 12),
			BtnText = C(255, 214, 180),
			PrimaryFrom = C(255, 110, 24),
			PrimaryTo = C(220, 34, 34),
			PrimaryText = C(255, 255, 255)
		};
		ThemeDef themeDef6 = new ThemeDef
		{
			Name = "樱色电波",
			Effect = "none",
			Dark = true,
			Animated = false,
			BgTop = C(18, 6, 18),
			BgMid = C(40, 13, 34),
			BgBottom = C(10, 4, 12),
			Card = C(32, 14, 32),
			CardAlpha = 195,
			CardBorder = C(255, 120, 190),
			Accent = C(255, 120, 190),
			Accent2 = C(120, 220, 255),
			Text = C(255, 228, 242),
			SubText = C(202, 152, 182),
			TitleText = C(255, 214, 236),
			InputBack = C(22, 10, 24),
			InputText = C(255, 232, 245),
			BtnBack = C(48, 20, 44),
			BtnText = C(255, 214, 235),
			PrimaryFrom = C(255, 100, 170),
			PrimaryTo = C(140, 110, 255),
			PrimaryText = C(255, 255, 255)
		};
		All = new ThemeDef[6] { themeDef, themeDef2, themeDef3, themeDef4, themeDef5, themeDef6 };
		Cur = All[0];
	}

	public static void Use(int idx)
	{
		if (idx < 0 || idx >= All.Length)
		{
			idx = 0;
		}
		Cur = All[idx];
		if (Changed != null)
		{
			Changed(null, EventArgs.Empty);
		}
	}

	public static int Find(string name)
	{
		for (int i = 0; i < All.Length; i++)
		{
			if (string.Equals(All[i].Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return 1;
	}
}
public static class UiFonts
{
	public static readonly Font Normal = new Font("Microsoft YaHei", 9f);

	public static readonly Font Bold = new Font("Microsoft YaHei", 9f, FontStyle.Bold);

	public static readonly Font Title = new Font("Microsoft YaHei", 11f, FontStyle.Bold);
}
public static class PaintUtil
{
	public static GraphicsPath RoundRect(Rectangle r, int radius)
	{
		int num = radius * 2;
		if (num > r.Width)
		{
			num = r.Width;
		}
		if (num > r.Height)
		{
			num = r.Height;
		}
		GraphicsPath graphicsPath = new GraphicsPath();
		if (num <= 1)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static Color Blend(Color a, Color b, float t)
	{
		if (t < 0f)
		{
			t = 0f;
		}
		if (t > 1f)
		{
			t = 1f;
		}
		return Color.FromArgb((int)Math.Round((float)(int)a.A + (float)(b.A - a.A) * t), (int)Math.Round((float)(int)a.R + (float)(b.R - a.R) * t), (int)Math.Round((float)(int)a.G + (float)(b.G - a.G) * t), (int)Math.Round((float)(int)a.B + (float)(b.B - a.B) * t));
	}

	public static void Glow(Graphics g, float cx, float cy, float rx, float ry, Color c, int alpha)
	{
		if (rx <= 0f || ry <= 0f)
		{
			return;
		}
		RectangleF rect = new RectangleF(cx - rx, cy - ry, rx * 2f, ry * 2f);
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddEllipse(rect);
		using PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
		pathGradientBrush.CenterPoint = new PointF(cx, cy);
		pathGradientBrush.CenterColor = Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c);
		Color[] array = new Color[graphicsPath.PointCount];
		Color color = Color.FromArgb(0, c);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = color;
		}
		pathGradientBrush.SurroundColors = array;
		g.FillPath(pathGradientBrush, graphicsPath);
	}
}
public class FxCanvas : Panel
{
	private int tick;

	public FxCanvas()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	public void Step()
	{
		tick++;
		Invalidate(invalidateChildren: false);
	}

	public void Redraw()
	{
		Invalidate(invalidateChildren: true);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		Rectangle clientRectangle = ClientRectangle;
		if (clientRectangle.Width > 0 && clientRectangle.Height > 0)
		{
			int num = clientRectangle.Width;
			int num2 = clientRectangle.Height;
			using (LinearGradientBrush linearGradientBrush = new LinearGradientBrush(new Rectangle(0, 0, num, num2 + 1), cur.BgTop, cur.BgBottom, 90f))
			{
				ColorBlend colorBlend = new ColorBlend(3);
				colorBlend.Colors = new Color[3] { cur.BgTop, cur.BgMid, cur.BgBottom };
				colorBlend.Positions = new float[3] { 0f, 0.45f, 1f };
				linearGradientBrush.InterpolationColors = colorBlend;
				graphics.FillRectangle(linearGradientBrush, clientRectangle);
			}
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
		}
	}

	private void DrawCyber(Graphics g, int w, int h, ThemeDef t)
	{
		float num = 0.5f + 0.5f * (float)Math.Sin((double)tick * 0.05);
		PaintUtil.Glow(g, (float)w * 0.15f, (float)h * 0.22f, (float)w * 0.48f, (float)h * 0.36f, t.Accent2, 66);
		PaintUtil.Glow(g, (float)w * 0.88f, (float)h * 0.7f, (float)w * 0.5f, (float)h * 0.42f, t.Accent, 52);
		PaintUtil.Glow(g, (float)w * 0.5f, (float)h * 0.46f, 190f + num * 16f, 150f + num * 12f, t.Accent2, 70);
		PaintUtil.Glow(g, (float)w * 0.5f, (float)h * 0.46f, 96f, 70f, Color.White, 34 + (int)(num * 12f));
		float num2 = (float)h * 0.46f;
		float x = (float)w * 0.5f;
		float y = num2 - (float)h * 0.12f;
		using (Pen pen = new Pen(Color.FromArgb(80, t.Accent), 1f))
		{
			for (int i = 0; i <= 12; i++)
			{
				float num3 = ((float)i + (float)(tick % 36) / 36f) / 12f;
				float num4 = num2 + (float)Math.Pow(num3, 2.15) * ((float)h - num2 + 24f);
				if (!(num4 > (float)h + 2f))
				{
					int val = 26 + (int)(num3 * 78f);
					pen.Color = Color.FromArgb(Math.Min(140, val), t.Accent);
					g.DrawLine(pen, 0f, num4, w, num4);
				}
			}
		}
		using (Pen pen2 = new Pen(Color.FromArgb(50, t.Accent2), 1f))
		{
			for (int j = -14; j <= 14; j++)
			{
				float x2 = (float)w * 0.5f + (float)j * ((float)w / 10f);
				g.DrawLine(pen2, x, y, x2, (float)h + 40f);
			}
		}
		float num5 = (float)(tick * 7 % (h + 100)) - 50f;
		using (Pen pen3 = new Pen(Color.FromArgb(95, t.Accent), 1.6f))
		{
			g.DrawLine(pen3, 0f, num5, w, num5);
		}
		PaintUtil.Glow(g, (float)w * 0.5f, num5, (float)w * 0.55f, 22f, t.Accent, 24);
		int num6 = 14;
		for (int k = 0; k < num6; k++)
		{
			float num7 = (float)((k * 173 + 37) % 1000) / 1000f * (float)w;
			float num8 = 0.5f + (float)(k % 5) * 0.22f;
			float num9 = (float)h - ((float)tick * num8 * 2.2f + (float)(k * 97)) % (float)(h + 80);
			float num10 = 1.2f + (float)(k % 3) * 0.7f;
			int num11 = 70 + (int)(44.0 * Math.Sin((double)tick * 0.09 + (double)k));
			if (num11 < 12)
			{
				num11 = 12;
			}
			Color baseColor = ((k % 2 == 0) ? t.Accent : t.Accent2);
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(num11 / 4, baseColor)))
			{
				g.FillEllipse(brush, num7 - num10 * 3f, num9 - num10 * 3f, num10 * 6f, num10 * 6f);
			}
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb(num11, baseColor));
			g.FillEllipse(brush2, num7 - num10, num9 - num10, num10 * 2f, num10 * 2f);
		}
	}

	private void DrawStar(Graphics g, int w, int h, ThemeDef t)
	{
		PaintUtil.Glow(g, (float)w * 0.24f, (float)h * 0.26f, (float)w * 0.46f, (float)h * 0.36f, Color.FromArgb(120, 90, 255), 78);
		PaintUtil.Glow(g, (float)w * 0.82f, (float)h * 0.66f, (float)w * 0.44f, (float)h * 0.36f, Color.FromArgb(60, 150, 255), 62);
		PaintUtil.Glow(g, (float)w * 0.6f, (float)h * 0.1f, (float)w * 0.2f, (float)h * 0.12f, Color.FromArgb(255, 150, 220), 40);
		int num = 30;
		for (int i = 0; i < num; i++)
		{
			float num2 = (float)((i * 7919 + 131) % 1000) / 1000f * (float)w;
			float num3 = (float)((i * 104729 + 97) % 1000) / 1000f * (float)h;
			float num4 = 0.35f + 0.65f * (float)Math.Abs(Math.Sin((double)tick * 0.045 + (double)i * 0.7));
			int val = 45 + (int)(175f * num4);
			float num5;
			if (i % 17 != 0)
			{
				num5 = ((i % 5 == 0) ? 1.8f : 1.15f);
			}
			else
			{
				num5 = 2.6f;
			}
			Color color;
			if (i % 3 != 0)
			{
				color = ((i % 7 == 0) ? Color.FromArgb(255, 220, 240) : Color.White);
			}
			else
			{
				color = Color.FromArgb(190, 220, 255);
			}
			if (i % 17 == 0)
			{
				PaintUtil.Glow(g, num2, num3, 12f, 12f, color, Math.Min(120, val));
			}
			using SolidBrush brush = new SolidBrush(Color.FromArgb(Math.Min(255, val), color));
			g.FillEllipse(brush, num2 - num5, num3 - num5, num5 * 2f, num5 * 2f);
		}
		int num6 = tick % 150;
		if (num6 < 30)
		{
			float num7 = (float)num6 / 30f;
			float num8 = (float)w * 0.18f + num7 * (float)w * 0.52f;
			float num9 = (float)h * 0.1f + num7 * (float)h * 0.34f;
			float x = num8 - 84f;
			float y = num9 - 36f;
			using (Pen pen = new Pen(Color.FromArgb((int)(210f * (1f - num7)), 255, 255, 255), 2.2f))
			{
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				g.DrawLine(pen, x, y, num8, num9);
			}
			PaintUtil.Glow(g, num8, num9, 18f, 18f, Color.White, (int)(150f * (1f - num7)));
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb((int)(240f * (1f - num7)), 255, 255, 255));
			g.FillEllipse(brush2, num8 - 2.4f, num9 - 2.4f, 4.8f, 4.8f);
		}
	}

	private void DrawAurora(Graphics g, int w, int h, ThemeDef t)
	{
		PaintUtil.Glow(g, (float)w * 0.5f, (float)h * 0.08f, (float)w * 0.75f, (float)h * 0.3f, t.Accent, 46);
		PaintUtil.Glow(g, (float)w * 0.1f, (float)h * 0.8f, (float)w * 0.45f, (float)h * 0.32f, t.Accent2, 40);
		int num = 16;
		for (int i = 0; i < num; i++)
		{
			float num2 = (float)((i * 7919 + 53) % 1000) / 1000f * (float)w;
			float num3 = (float)((i * 104729 + 311) % 1000) / 1000f * (float)h;
			int alpha = 50 + (int)(80.0 * Math.Abs(Math.Sin((double)tick * 0.03 + (double)i)));
			using SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, 220, 245, 255));
			g.FillEllipse(brush, num2 - 1.1f, num3 - 1.1f, 2.2f, 2.2f);
		}
		for (int j = 0; j < 4; j++)
		{
			Color[] array = new Color[4]
			{
				t.Accent,
				Color.FromArgb(80, 190, 255),
				t.Accent2,
				Color.FromArgb(90, 255, 150)
			};
			Color baseColor = array[j % array.Length];
			float num4 = (float)h * (0.16f + (float)j * 0.15f);
			float num5 = 42f + (float)j * 10f;
			float num6 = 0.008f + (float)j * 0.0014f;
			float num7 = 0.022f + (float)j * 0.007f;
			float num8 = (float)j * 2.1f;
			float num9 = 86f + (float)j * 14f;
			using GraphicsPath graphicsPath = new GraphicsPath();
			float[] array2 = new float[w / 12 + 2];
			int num10 = 0;
			for (int k = 0; k <= w + 12; k += 12)
			{
				float num11 = num4 + num5 * (float)Math.Sin((float)k * num6 + (float)tick * num7 + num8) + 16f * (float)Math.Sin((float)k * 0.021f - (float)tick * 0.013f + (float)j * 1.3f);
				array2[num10++] = num11;
			}
			PointF[] array3 = new PointF[num10];
			PointF[] array4 = new PointF[num10];
			for (int l = 0; l < num10; l++)
			{
				float num12 = (float)l * 12f;
				float num13 = array2[l];
				float num14 = num13 + num9 + 22f * (float)Math.Sin(num12 * 0.012f + (float)tick * 0.02f + (float)j * 1.7f);
				ref PointF reference = ref array3[l];
				reference = new PointF(num12, num13);
				ref PointF reference2 = ref array4[num10 - 1 - l];
				reference2 = new PointF(num12, num14);
			}
			graphicsPath.AddLines(array3);
			graphicsPath.AddLines(array4);
			graphicsPath.CloseFigure();
			float num15 = num4 - num5 - 24f;
			float num16 = num4 + num5 + num9 + 60f;
			using LinearGradientBrush linearGradientBrush = new LinearGradientBrush(new RectangleF(0f, num15, w, Math.Max(10f, num16 - num15)), Color.FromArgb(0, baseColor), Color.FromArgb(0, baseColor), 90f);
			ColorBlend colorBlend = new ColorBlend(4);
			colorBlend.Colors = new Color[4]
			{
				Color.FromArgb(0, baseColor),
				Color.FromArgb(72, baseColor),
				Color.FromArgb(96, baseColor),
				Color.FromArgb(0, baseColor)
			};
			colorBlend.Positions = new float[4] { 0f, 0.32f, 0.58f, 1f };
			linearGradientBrush.InterpolationColors = colorBlend;
			g.FillPath(linearGradientBrush, graphicsPath);
		}
	}

	private void DrawLava(Graphics g, int w, int h, ThemeDef t)
	{
		float num = 0.5f + 0.5f * (float)Math.Sin((float)tick * 0.06f);
		PaintUtil.Glow(g, (float)w * 0.5f, (float)h * 1.02f, (float)w * 0.95f, (float)h * 0.46f, Color.FromArgb(255, 96, 20), 120 + (int)(num * 26f));
		PaintUtil.Glow(g, (float)w * 0.5f, (float)h * 0.96f, (float)w * 0.62f, (float)h * 0.26f, Color.FromArgb(255, 190, 60), 70 + (int)(num * 18f));
		PaintUtil.Glow(g, (float)w * 0.12f, (float)h * 0.18f, (float)w * 0.4f, (float)h * 0.3f, Color.FromArgb(255, 60, 20), 34);
		PaintUtil.Glow(g, (float)w * 0.9f, (float)h * 0.3f, (float)w * 0.35f, (float)h * 0.3f, Color.FromArgb(255, 80, 20), 30);
		using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, h - 130, w, 130), Color.FromArgb(0, 255, 120, 30), Color.FromArgb(72 + (int)(num * 30f), 255, 120, 30), 90f))
		{
			g.FillRectangle(brush, 0, h - 130, w, 130);
		}
		int num2 = 18;
		for (int i = 0; i < num2; i++)
		{
			float num3 = (float)((i * 197 + 23) % 1000) / 1000f * (float)w;
			float num4 = 0.8f + (float)(i % 4) * 0.55f;
			float num5 = (float)h - ((float)tick * num4 * 2.3f + (float)(i * 67)) % (float)(h + 60) + 20f;
			float num6 = num3 + 10f * (float)Math.Sin((float)tick * 0.05f + (float)i);
			float num7 = 1.2f + (float)(i % 4) * 0.75f;
			int num8 = 120 + (int)(80.0 * Math.Sin((float)tick * 0.1f + (float)i * 1.7f));
			if (num8 < 40)
			{
				num8 = 40;
			}
			Color baseColor;
			if (i % 3 != 0)
			{
				baseColor = ((i % 3 == 1) ? Color.FromArgb(255, 150, 50) : Color.FromArgb(255, 90, 30));
			}
			else
			{
				baseColor = Color.FromArgb(255, 230, 140);
			}
			using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(num8 / 5, baseColor)))
			{
				g.FillEllipse(brush2, num6 - num7 * 4f, num5 - num7 * 4f, num7 * 8f, num7 * 8f);
			}
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(Math.Min(255, num8), baseColor));
			g.FillEllipse(brush3, num6 - num7, num5 - num7, num7 * 2f, num7 * 2f);
		}
	}

	private void DrawSakura(Graphics g, int w, int h, ThemeDef t)
	{
		PaintUtil.Glow(g, (float)w * 0.82f, (float)h * 0.16f, (float)w * 0.42f, (float)h * 0.3f, Color.FromArgb(255, 120, 190), 58);
		PaintUtil.Glow(g, (float)w * 0.12f, (float)h * 0.72f, (float)w * 0.42f, (float)h * 0.32f, Color.FromArgb(120, 200, 255), 44);
		PaintUtil.Glow(g, (float)w * 0.48f, (float)h * 0.45f, (float)w * 0.3f, (float)h * 0.25f, Color.FromArgb(255, 160, 210), 30);
		for (int i = 0; i < 12; i++)
		{
			float cx = (float)((i * 7919 + 19) % 1000) / 1000f * (float)w;
			float cy = (float)((i * 104729 + 7) % 1000) / 1000f * (float)h;
			float num = 0.3f + 0.7f * (float)Math.Abs(Math.Sin((double)tick * 0.06 + (double)((float)i * 1.1f)));
			int alpha = (int)(140f * num);
			PaintUtil.Glow(g, cx, cy, 7f, 7f, Color.FromArgb(255, 200, 230), alpha);
		}
		int num2 = 14;
		for (int j = 0; j < num2; j++)
		{
			float num3 = (float)((j * 233 + 41) % 1000) / 1000f * (float)w;
			float num4 = 0.7f + (float)(j % 3) * 0.45f;
			float dy = ((float)tick * num4 * 2f + (float)(j * 61)) % (float)(h + 80) - 40f;
			float dx = num3 + 30f * (float)Math.Sin((float)tick * 0.035f + (float)j * 1.3f) + 16f * (float)Math.Sin((float)tick * 0.012f + (float)j);
			float num5 = 5f + (float)(j % 4) * 0.9f;
			float num6 = num5 * 0.52f;
			float angle = (float)tick * 0.06f * ((j % 2 == 0) ? 1f : (-1f)) + (float)j * 37f;
			int num7 = 130 + (int)(60.0 * Math.Sin((float)tick * 0.07f + (float)j));
			if (num7 < 70)
			{
				num7 = 70;
			}
			GraphicsState gstate = g.Save();
			g.TranslateTransform(dx, dy);
			g.RotateTransform(angle);
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(num7, (j % 4 == 0) ? Color.FromArgb(255, 190, 225) : Color.FromArgb(255, 140, 200))))
			{
				g.FillEllipse(brush, 0f - num5, 0f - num6, num5 * 2f, num6 * 2f);
			}
			using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(Math.Min(255, num7 / 2), 255, 245, 250)))
			{
				g.FillEllipse(brush2, (0f - num5) * 0.5f, (0f - num6) * 0.6f, num5 * 0.6f, num6 * 0.5f);
			}
			g.Restore(gstate);
		}
	}
}
public class FxGroup : Panel
{
	public FxGroup()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		AutoSize = false;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle rectangle = new Rectangle(0, 0, Width - 1, Height - 1);
		if (rectangle.Width < 6 || rectangle.Height < 6)
		{
			return;
		}
		using (GraphicsPath path = PaintUtil.RoundRect(rectangle, 12))
		{
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(cur.CardAlpha, cur.Card)))
			{
				graphics.FillPath(brush, path);
			}
			Rectangle rect = new Rectangle(0, 0, Width, Math.Min(Height, 46));
			using (LinearGradientBrush brush2 = new LinearGradientBrush(rect, Color.FromArgb(cur.Dark ? 26 : 160, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
			{
				graphics.FillPath(brush2, path);
			}
			if (cur.Dark)
			{
				using (Pen pen = new Pen(Color.FromArgb(40, cur.Accent), 4f))
				{
					graphics.DrawPath(pen, path);
				}
				using (Pen pen2 = new Pen(Color.FromArgb(150, cur.CardBorder), 1.3f))
				{
					graphics.DrawPath(pen2, path);
				}
				Rectangle r = Rectangle.Inflate(rectangle, -2, -2);
				using GraphicsPath path2 = PaintUtil.RoundRect(r, 10);
				using Pen pen3 = new Pen(Color.FromArgb(26, 255, 255, 255), 1f);
				graphics.DrawPath(pen3, path2);
			}
			else
			{
				using Pen pen4 = new Pen(Color.FromArgb(210, cur.CardBorder), 1.2f);
				graphics.DrawPath(pen4, path);
			}
		}
		using (SolidBrush brush3 = new SolidBrush(cur.Accent))
		{
			graphics.FillRectangle(brush3, 12, 8, 3, 13);
			if (cur.Dark)
			{
				PaintUtil.Glow(graphics, 13.5f, 14.5f, 12f, 12f, cur.Accent, 80);
			}
		}
		using (SolidBrush brush4 = new SolidBrush(cur.TitleText))
		{
			graphics.DrawString(Text, UiFonts.Bold, brush4, 20f, 6f);
		}
		if (!cur.Dark)
		{
			return;
		}
		Rectangle rect2 = new Rectangle(12, 23, Math.Max(0, Width - 24), 1);
		if (rect2.Width <= 8)
		{
			return;
		}
		using LinearGradientBrush brush5 = new LinearGradientBrush(rect2, Color.FromArgb(110, cur.Accent), Color.FromArgb(0, cur.Accent2), 0f);
		graphics.FillRectangle(brush5, rect2);
	}
}
public class FxButton : Control
{
	private bool hover;

	public bool Primary;

	public FxButton()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		AutoSize = false;
		Cursor = Cursors.Default;
		EventHandler value = (object param0, EventArgs param1) =>
		{
			hover = true;
			Invalidate();
		};
		MouseEnter += value;
		MouseLeave += (object param0, EventArgs param1) =>
		{
			hover = false;
			Invalidate();
		};
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		bool primary = Primary;
		Color color;
		Color color2;
		Color color3;
		if (!Enabled)
		{
			color = (cur.Dark ? Color.FromArgb(60, cur.BtnBack) : Color.FromArgb(226, 232, 240));
			color2 = color;
			color3 = (cur.Dark ? Color.FromArgb(120, cur.SubText) : Color.FromArgb(148, 163, 184));
		}
		else if (primary)
		{
			color = cur.PrimaryFrom;
			color2 = cur.PrimaryTo;
			color3 = cur.PrimaryText;
			if (hover)
			{
				color = PaintUtil.Blend(color, Color.White, 0.18f);
				color2 = PaintUtil.Blend(color2, Color.White, 0.18f);
			}
		}
		else if (cur.Dark)
		{
			color = PaintUtil.Blend(cur.Card, cur.Accent, hover ? 0.26f : 0.12f);
			color2 = PaintUtil.Blend(cur.Card, cur.Accent2, hover ? 0.22f : 0.08f);
			color3 = cur.BtnText;
		}
		else
		{
			color = (hover ? Color.FromArgb(226, 232, 240) : cur.BtnBack);
			color2 = color;
			color3 = cur.BtnText;
		}
		using (GraphicsPath path = PaintUtil.RoundRect(r, 8))
		{
			using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), Math.Max(2, Height)), color, color2, 0f))
			{
				graphics.FillPath(brush, path);
			}
			if (Enabled && cur.Dark && primary)
			{
				using Pen pen = new Pen(Color.FromArgb(hover ? 200 : 110, cur.Accent), 1.6f);
				graphics.DrawPath(pen, path);
			}
			if (cur.Dark)
			{
				int alpha;
				if (Enabled)
				{
					alpha = (primary ? 170 : 120);
				}
				else
				{
					alpha = 40;
				}
				using Pen pen2 = new Pen(Color.FromArgb(alpha, (cur.Dark && primary) ? Color.White : cur.CardBorder), 1.1f);
				graphics.DrawPath(pen2, path);
			}
			else
			{
				using Pen pen3 = new Pen(primary ? Color.FromArgb(20, 0, 0, 0) : cur.CardBorder, 1f);
				graphics.DrawPath(pen3, path);
			}
			Rectangle rectangle = new Rectangle(0, 0, Width, Math.Max(2, Height / 2));
			using (GraphicsPath path2 = PaintUtil.RoundRect(rectangle, 8))
			{
				using LinearGradientBrush brush2 = new LinearGradientBrush(rectangle, Color.FromArgb(primary ? 60 : 26, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
				graphics.FillPath(brush2, path2);
			}
			if (hover && Enabled && cur.Dark && primary)
			{
				PaintUtil.Glow(graphics, (float)Width * 0.5f, (float)Height * 0.5f, (float)Width * 0.5f, (float)Height * 0.55f, cur.Accent, 26);
			}
		}
		StringFormat stringFormat = new StringFormat();
		stringFormat.Alignment = StringAlignment.Center;
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		stringFormat.FormatFlags = StringFormatFlags.NoWrap;
		using SolidBrush brush3 = new SolidBrush(color3);
		graphics.DrawString(Text, UiFonts.Bold, brush3, new RectangleF(0f, 0f, Width, Height), stringFormat);
	}
}
public class FxComboItems : IEnumerable
{
	private readonly List<object> list = new List<object>();

	private readonly FxCombo owner;

	public int Count => list.Count;

	public object this[int i] => list[i];

	public FxComboItems(FxCombo o)
	{
		owner = o;
	}

	public int Add(object o)
	{
		list.Add(o);
		return list.Count - 1;
	}

	public void Clear()
	{
		list.Clear();
		owner.ResetSelection();
	}

	public int IndexOf(object o)
	{
		return list.IndexOf(o);
	}

	public IEnumerator GetEnumerator()
	{
		return list.GetEnumerator();
	}
}
public class FxCombo : Control
{
	public FxComboItems Items;

	private int sel = -1;

	private bool hover;

	private Form pop;

	public int SelectedIndex
	{
		get
		{
			if (sel < 0 || sel >= Items.Count)
			{
				return -1;
			}
			return sel;
		}
		set
		{
			int num = value;
			if (num < -1)
			{
				num = -1;
			}
			if (num >= Items.Count)
			{
				num = Items.Count - 1;
			}
			if (num != sel)
			{
				sel = num;
				Invalidate();
				if (SelectedIndexChanged != null)
				{
					SelectedIndexChanged(this, EventArgs.Empty);
				}
			}
		}
	}

	public object SelectedItem
	{
		get
		{
			int selectedIndex = SelectedIndex;
			if (selectedIndex < 0)
			{
				return null;
			}
			return Items[selectedIndex];
		}
		set
		{
			SelectedIndex = ((value == null) ? (-1) : Items.IndexOf(value));
		}
	}

	public event EventHandler SelectedIndexChanged;

	public event EventHandler DropDown;

	public FxCombo()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		Cursor = Cursors.Hand;
		TabStop = true;
		Items = new FxComboItems(this);
		EventHandler value = (object param0, EventArgs param1) =>
		{
			hover = true;
			Invalidate();
		};
		MouseEnter += value;
		MouseLeave += (object param0, EventArgs param1) =>
		{
			hover = false;
			Invalidate();
		};
		GotFocus += (object param0, EventArgs param1) =>
		{
			Invalidate();
		};
		LostFocus += (object param0, EventArgs param1) =>
		{
			Invalidate();
		};
	}

	public void ResetSelection()
	{
		sel = -1;
		Invalidate();
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		base.OnEnabledChanged(e);
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
		using (GraphicsPath path = PaintUtil.RoundRect(r, 6))
		{
			Color color;
			if (Enabled)
			{
				color = cur.InputBack;
			}
			else
			{
				color = (cur.Dark ? PaintUtil.Blend(cur.InputBack, Color.Black, 0.15f) : Color.FromArgb(241, 245, 249));
			}
			using (SolidBrush brush = new SolidBrush(color))
			{
				graphics.FillPath(brush, path);
			}
			Color color2;
			if ((Focused || hover) && Enabled)
			{
				color2 = cur.Accent;
			}
			else
			{
				color2 = (cur.Dark ? Color.FromArgb(120, cur.CardBorder) : cur.CardBorder);
			}
			using Pen pen = new Pen(color2, 1.2f);
			graphics.DrawPath(pen, path);
		}
		string text = ((SelectedItem == null) ? "" : SelectedItem.ToString());
		if (text == null)
		{
			text = "";
		}
		RectangleF layoutRectangle = new RectangleF(8f, 0f, Math.Max(0, Width - 30), Height);
		StringFormat stringFormat = new StringFormat();
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		stringFormat.FormatFlags = StringFormatFlags.NoWrap;
		using (SolidBrush brush2 = new SolidBrush(Enabled ? cur.InputText : cur.SubText))
		{
			graphics.DrawString(text, Font, brush2, layoutRectangle, stringFormat);
		}
		float num = (float)Width - 15f;
		float num2 = (float)Height / 2f - 1f;
		using Pen pen2 = new Pen(Enabled ? cur.Accent : cur.SubText, 1.8f);
		pen2.StartCap = LineCap.Round;
		pen2.EndCap = LineCap.Round;
		graphics.DrawLines(pen2, new PointF[3]
		{
			new PointF(num - 5f, num2 - 2f),
			new PointF(num, num2 + 3f),
			new PointF(num + 5f, num2 - 2f)
		});
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && Enabled)
		{
			OpenDrop();
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (!Enabled)
		{
			return;
		}
		if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Right)
		{
			if (Items.Count > 0)
			{
				SelectedIndex = Math.Min(Items.Count - 1, SelectedIndex + 1);
			}
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Left)
		{
			if (Items.Count > 0)
			{
				SelectedIndex = Math.Max(0, SelectedIndex - 1);
			}
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Space)
		{
			OpenDrop();
		}
	}

	private void OpenDrop()
	{
		if (pop != null && !pop.IsDisposed)
		{
			pop.Close();
			pop = null;
			return;
		}
		if (DropDown != null)
		{
			DropDown(this, EventArgs.Empty);
		}
		if (Items.Count == 0)
		{
			return;
		}
		ThemeDef cur = Themes.Cur;
		Form p = new Form();
		p.FormBorderStyle = FormBorderStyle.None;
		p.ShowInTaskbar = false;
		p.StartPosition = FormStartPosition.Manual;
		p.BackColor = cur.Accent;
		p.Padding = new Padding(1);
		ListBox lb = new ListBox();
		lb.Dock = DockStyle.Fill;
		lb.DrawMode = DrawMode.OwnerDrawFixed;
		lb.BorderStyle = BorderStyle.None;
		lb.ItemHeight = 22;
		lb.IntegralHeight = false;
		lb.BackColor = cur.InputBack;
		lb.ForeColor = cur.InputText;
		lb.Font = Font;
		for (int i = 0; i < Items.Count; i++)
		{
			object obj = Items[i];
			lb.Items.Add((obj == null) ? "" : obj.ToString());
		}
		lb.SelectedIndex = SelectedIndex;
		lb.DrawItem += (object s, DrawItemEventArgs de) =>
		{
			ThemeDef cur2 = Themes.Cur;
			Color color = (((de.State & DrawItemState.Selected) == DrawItemState.Selected) ? PaintUtil.Blend(cur2.InputBack, cur2.Accent, 0.38f) : cur2.InputBack);
			using (SolidBrush brush = new SolidBrush(color))
			{
				de.Graphics.FillRectangle(brush, de.Bounds);
			}
			if (de.Index >= 0)
			{
				string s2 = ((lb.Items[de.Index] == null) ? "" : lb.Items[de.Index].ToString());
				StringFormat format = new StringFormat
				{
					LineAlignment = StringAlignment.Center,
					Trimming = StringTrimming.EllipsisCharacter,
					FormatFlags = StringFormatFlags.NoWrap
				};
				using SolidBrush brush2 = new SolidBrush(cur2.InputText);
				de.Graphics.DrawString(s2, lb.Font, brush2, new RectangleF(de.Bounds.X + 6, de.Bounds.Y, de.Bounds.Width - 12, de.Bounds.Height), format);
			}
		};
		lb.Click += (object param0, EventArgs param1) =>
		{
			int selectedIndex = lb.SelectedIndex;
			try
			{
				p.Close();
			}
			catch
			{
			}
			pop = null;
			if (selectedIndex >= 0)
			{
				SelectedIndex = selectedIndex;
			}
		};
		p.Controls.Add(lb);
		int num = Math.Min(264, Items.Count * 22 + 2);
		Point point = PointToScreen(new Point(0, Height));
		Rectangle workingArea = Screen.FromControl(this).WorkingArea;
		int num2 = point.Y;
		if (num2 + num > workingArea.Bottom)
		{
			num2 = PointToScreen(new Point(0, 0)).Y - num;
			if (num2 < workingArea.Top)
			{
				num2 = workingArea.Top;
			}
		}
		p.Location = new Point(point.X, num2);
		p.Width = Width;
		p.Height = num;
		p.Deactivate += (object param0, EventArgs param1) =>
		{
			try
			{
				p.Close();
			}
			catch
			{
			}
			if (pop == p)
			{
				pop = null;
			}
		};
		pop = p;
		p.Show(FindForm());
	}
}
public class FxCheckBox : Control
{
	private bool chk;

	public bool Checked
	{
		get
		{
			return chk;
		}
		set
		{
			if (chk != value)
			{
				chk = value;
				Invalidate();
				if (CheckedChanged != null)
				{
					CheckedChanged(this, EventArgs.Empty);
				}
			}
		}
	}

	public event EventHandler CheckedChanged;

	public FxCheckBox()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		AutoSize = false;
		Font = UiFonts.Normal;
		Height = 24;
		TabStop = false;
		Cursor = Cursors.Default;
	}

	protected override void OnClick(EventArgs e)
	{
		Checked = !chk;
		base.OnClick(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int num = 16;
		int num2 = (Height - num) / 2;
		Rectangle rectangle = new Rectangle(1, num2, num - 1, num - 1);
		using (GraphicsPath path = PaintUtil.RoundRect(rectangle, 4))
		{
			using (SolidBrush brush = new SolidBrush(cur.InputBack))
			{
				graphics.FillPath(brush, path);
			}
			if (chk)
			{
				using (LinearGradientBrush brush2 = new LinearGradientBrush(rectangle, cur.Accent, cur.Accent2, 45f))
				{
					graphics.FillPath(brush2, path);
				}
				if (cur.Dark)
				{
					PaintUtil.Glow(graphics, (float)rectangle.X + 8f, (float)rectangle.Y + 8f, 14f, 14f, cur.Accent, 70);
				}
				using Pen pen = new Pen(Color.FromArgb(255, 255, 255), 2.2f);
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				graphics.DrawLines(pen, new PointF[3]
				{
					new PointF(4.6f, (float)num2 + 8.2f),
					new PointF(7.4f, (float)num2 + 10.9f),
					new PointF(12.4f, (float)num2 + 4.8f)
				});
			}
			using Pen pen2 = new Pen(Color.FromArgb(chk ? 220 : 130, cur.Dark ? cur.Accent : cur.CardBorder), 1.3f);
			graphics.DrawPath(pen2, path);
		}
		StringFormat stringFormat = new StringFormat();
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.Trimming = StringTrimming.EllipsisCharacter;
		stringFormat.FormatFlags = StringFormatFlags.NoWrap;
		using SolidBrush brush3 = new SolidBrush(Enabled ? cur.Text : cur.SubText);
		graphics.DrawString(Text, Font, brush3, new RectangleF(24f, 0f, Math.Max(0, Width - 26), Height), stringFormat);
	}
}
public class FxTrackBar : Control
{
	private int min;

	private int max = 100;

	private int val;

	public int Minimum
	{
		get
		{
			return min;
		}
		set
		{
			min = value;
			if (val < min)
			{
				val = min;
			}
			Invalidate();
		}
	}

	public int Maximum
	{
		get
		{
			return max;
		}
		set
		{
			max = value;
			if (max <= min)
			{
				max = min + 1;
			}
			if (val > max)
			{
				val = max;
			}
			Invalidate();
		}
	}

	public int Value
	{
		get
		{
			return val;
		}
		set
		{
			int num = value;
			if (num < min)
			{
				num = min;
			}
			if (num > max)
			{
				num = max;
			}
			if (num != val)
			{
				val = num;
				Invalidate();
			}
		}
	}

	public event EventHandler Scroll;

	public FxTrackBar()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Color.Transparent;
		TabStop = false;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int num = 10;
		int num2 = 7;
		int num3 = Height / 2;
		RectangleF value = new RectangleF(num, (float)num3 - (float)num2 / 2f, Math.Max(4, Width - num * 2), num2);
		using (GraphicsPath path = PaintUtil.RoundRect(Rectangle.Round(value), num2 / 2))
		{
			using (SolidBrush brush = new SolidBrush(cur.InputBack))
			{
				graphics.FillPath(brush, path);
			}
			using Pen pen = new Pen(Color.FromArgb(120, cur.CardBorder), 1f);
			graphics.DrawPath(pen, path);
		}
		float num4 = ((max > min) ? ((float)(val - min) / (float)(max - min)) : 0f);
		float num5 = (float)num + num4 * (float)(Width - num * 2);
		if (num5 > (float)num)
		{
			RectangleF value2 = new RectangleF(num, (float)num3 - (float)num2 / 2f, num5 - (float)num, num2);
			using GraphicsPath path2 = PaintUtil.RoundRect(Rectangle.Round(value2), num2 / 2);
			using LinearGradientBrush brush2 = new LinearGradientBrush(new Rectangle(num, num3 - num2, Math.Max(4, Width), num2 * 2 + 2), cur.Accent, cur.Accent2, 0f);
			graphics.FillPath(brush2, path2);
		}
		PaintUtil.Glow(graphics, num5, num3, 18f, 18f, cur.Accent, cur.Dark ? 120 : 70);
		using (SolidBrush brush3 = new SolidBrush(cur.Dark ? Color.FromArgb(250, 250, 255) : Color.White))
		{
			graphics.FillEllipse(brush3, num5 - 8f, (float)num3 - 8f, 16f, 16f);
		}
		using Pen pen2 = new Pen(cur.Accent, 2.2f);
		graphics.DrawEllipse(pen2, num5 - 8f, (float)num3 - 8f, 16f, 16f);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			Capture = true;
			SetFromX(e.X);
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (Capture && e.Button == MouseButtons.Left)
		{
			SetFromX(e.X);
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		Capture = false;
	}

	private void SetFromX(int x)
	{
		int num = 10;
		float num2 = (float)(x - num) / (float)Math.Max(1, Width - num * 2);
		if (num2 < 0f)
		{
			num2 = 0f;
		}
		if (num2 > 1f)
		{
			num2 = 1f;
		}
		int num3 = min + (int)Math.Round(num2 * (float)(max - min));
		if (num3 != val)
		{
			val = num3;
			Invalidate();
			if (Scroll != null)
			{
				Scroll(this, EventArgs.Empty);
			}
		}
	}
}
public class FxPage : Panel
{
	public FxPage()
	{
		SetStyle(ControlStyles.SupportsTransparentBackColor, value: true);
		BackColor = Color.Transparent;
	}
}
public class MeterPanel : Panel
{
	private float level;

	private float lastPaint = -1f;

	public MeterPanel()
	{
		DoubleBuffered = true;
		BackColor = Color.FromArgb(15, 23, 42);
	}

	public void SetLevel(float v)
	{
		if (v < 0f)
		{
			v = 0f;
		}
		if (v > 1f)
		{
			v = 1f;
		}
		level = v;
		if (!(Math.Abs(level - lastPaint) < 0.02f))
		{
			lastPaint = level;
			Invalidate();
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		ThemeDef cur = Themes.Cur;
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		new Rectangle(0, 0, Width, Height);
		graphics.Clear(cur.InputBack);
		int num = (int)Math.Round((float)(Width - 3) * level);
		if (num > 1)
		{
			bool flag = level > 0.85f;
			Color color;
			if (flag)
			{
				color = Color.FromArgb(255, 80, 60);
			}
			else if (cur.Dark)
			{
				color = cur.Accent;
			}
			else
			{
				color = ((level > 0.6f) ? Color.FromArgb(217, 119, 6) : Color.FromArgb(22, 163, 74));
			}
			Color color2;
			if (flag)
			{
				color2 = Color.FromArgb(255, 180, 50);
			}
			else if (cur.Dark)
			{
				color2 = cur.Accent2;
			}
			else
			{
				color2 = ((level > 0.6f) ? Color.FromArgb(245, 158, 11) : Color.FromArgb(34, 197, 94));
			}
			Rectangle rect = new Rectangle(1, 1, Math.Min(num, Width - 3), Height - 3);
			using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(1, 1, Math.Max(2, Width - 3), Math.Max(2, Height - 3)), color, color2, 0f))
			{
				graphics.FillRectangle(brush, rect);
			}
			using (LinearGradientBrush brush2 = new LinearGradientBrush(rect, Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
			{
				graphics.FillRectangle(brush2, rect);
			}
			if (cur.Dark)
			{
				PaintUtil.Glow(graphics, num, (float)Height * 0.5f, 14f, 12f, flag ? Color.FromArgb(255, 120, 60) : cur.Accent, 110);
			}
		}
		using Pen pen = new Pen(Color.FromArgb(cur.Dark ? 140 : 255, cur.Dark ? cur.CardBorder : Color.FromArgb(71, 85, 105)), 1f);
		graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
	}
}
public class DeviceItem
{
	public string Name = "";

	public override string ToString()
	{
		return Name;
	}
}
public class SpeakerItem
{
	public string Label = "";

	public string Path = "";

	public override string ToString()
	{
		return Label;
	}
}
public class SlotItem
{
	public int idx = -1;

	public bool usable;

	public string Text = "";

	public override string ToString()
	{
		return Text;
	}
}
public class VoiceItem
{
	public string Label = "";

	public string Path = "";

	public override string ToString()
	{
		return Label;
	}
}
public class MonSourceItem
{
	public string Value = "";

	public string Text = "";

	public override string ToString()
	{
		return Text;
	}
}
public static class Http
{
	public static string Get(string url, int timeoutMs)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
			httpWebRequest.Method = "GET";
			httpWebRequest.Timeout = timeoutMs;
			httpWebRequest.ReadWriteTimeout = timeoutMs;
			httpWebRequest.Proxy = null;
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
		catch
		{
			return null;
		}
	}

	public static string Post(string url, string json, int timeoutMs)
	{
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
			httpWebRequest.Method = "POST";
			httpWebRequest.Timeout = timeoutMs;
			httpWebRequest.ReadWriteTimeout = timeoutMs;
			httpWebRequest.Proxy = null;
			httpWebRequest.ContentType = "application/json; charset=utf-8";
			byte[] bytes = Encoding.UTF8.GetBytes(json);
			using (Stream stream = httpWebRequest.GetRequestStream())
			{
				stream.Write(bytes, 0, bytes.Length);
			}
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
		catch (WebException ex)
		{
			if (ex.Response is HttpWebResponse httpWebResponse2)
			{
				using StreamReader streamReader2 = new StreamReader(httpWebResponse2.GetResponseStream(), Encoding.UTF8);
				return streamReader2.ReadToEnd();
			}
			return null;
		}
		catch
		{
			return null;
		}
	}
}
public static class Ini
{
	public static Dictionary<string, string> Read(string path)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(path))
		{
			return dictionary;
		}
		string[] array = File.ReadAllLines(path, Encoding.UTF8);
		foreach (string text in array)
		{
			string text2 = text.Trim();
			if (text2.Length != 0 && !text2.StartsWith("#"))
			{
				int num = text2.IndexOf('=');
				if (num > 0)
				{
					dictionary[text2.Substring(0, num).Trim()] = text2.Substring(num + 1).Trim();
				}
			}
		}
		return dictionary;
	}

	public static void Write(string path, Dictionary<string, string> d)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, string> item in d)
		{
			stringBuilder.AppendLine(item.Key + "=" + item.Value);
		}
		File.WriteAllText(path, stringBuilder.ToString(), Encoding.UTF8);
	}
}
public static class VcRename
{
	public class Endpoint
	{
		public string Kind = "";

		public string Guid = "";

		public string Desc = "";

		public string IfName = "";
	}

	public struct RenameResult
	{
		public bool Ok;

		public string Message;
	}

	private const string AudioRoot = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\MMDevices\\Audio";

	private const string PropDesc = "{a45c254e-df1c-4efd-8020-67d146a850e0},2";

	private const string PropIfName = "{b3f8fa53-0004-438e-9003-51a46e139bfc},6";

	public const int MaxNameLen = 24;

	private const int KEY_SET_VALUE = 2;

	private const uint REG_SZ = 1u;

	private static readonly IntPtr HKEY_LOCAL_MACHINE = new IntPtr(2147483650L);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern int RegOpenKeyExW(IntPtr hKey, string lpSubKey, uint ulOptions, int samDesired, out IntPtr phkResult);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern int RegSetValueExW(IntPtr hKey, string lpValueName, uint reserved, uint dwType, byte[] lpData, uint cbData);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern int RegCloseKey(IntPtr hKey);

	private static string ReadProp(string subKey, string valueName)
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(subKey + "\\Properties", writable: false);
			if (registryKey == null)
			{
				return "";
			}
			object value = registryKey.GetValue(valueName);
			return (value == null) ? "" : value.ToString();
		}
		catch
		{
			return "";
		}
	}

	public static List<Endpoint> FindCable()
	{
		List<Endpoint> list = new List<Endpoint>();
		string[] array = new string[2] { "Capture", "Render" };
		string[] array2 = array;
		foreach (string text in array2)
		{
			try
			{
				using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\MMDevices\\Audio\\" + text, writable: false);
				if (registryKey == null)
				{
					continue;
				}
				string[] subKeyNames = registryKey.GetSubKeyNames();
				foreach (string text2 in subKeyNames)
				{
					string subKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\MMDevices\\Audio\\" + text + "\\" + text2;
					string text3 = ReadProp(subKey, "{b3f8fa53-0004-438e-9003-51a46e139bfc},6");
					if (text3.IndexOf("Virtual Cable", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						Endpoint endpoint = new Endpoint();
						endpoint.Kind = text;
						endpoint.Guid = text2;
						endpoint.IfName = text3;
						endpoint.Desc = ReadProp(subKey, "{a45c254e-df1c-4efd-8020-67d146a850e0},2");
						list.Add(endpoint);
					}
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private static int WriteDesc(Endpoint ep, string value)
	{
		string lpSubKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\MMDevices\\Audio\\" + ep.Kind + "\\" + ep.Guid + "\\Properties";
		int num = RegOpenKeyExW(HKEY_LOCAL_MACHINE, lpSubKey, 0u, 2, out var phkResult);
		if (num != 0)
		{
			return num;
		}
		try
		{
			byte[] bytes = Encoding.Unicode.GetBytes(value + "\0");
			return RegSetValueExW(phkResult, "{a45c254e-df1c-4efd-8020-67d146a850e0},2", 0u, 1u, bytes, (uint)bytes.Length);
		}
		finally
		{
			RegCloseKey(phkResult);
		}
	}

	public static RenameResult Apply(string micName, string outName)
	{
		RenameResult result = new RenameResult
		{
			Ok = false
		};
		micName = (micName ?? "").Trim();
		outName = (outName ?? "").Trim();
		if (micName.Length == 0 || outName.Length == 0)
		{
			result.Message = "名称不能为空";
			return result;
		}
		if (micName.Length > 24 || outName.Length > 24)
		{
			result.Message = "名称最长 " + 24 + " 个字";
			return result;
		}
		List<Endpoint> list = FindCable();
		Endpoint endpoint = null;
		Endpoint endpoint2 = null;
		foreach (Endpoint item in list)
		{
			if (item.Kind == "Capture" && endpoint == null)
			{
				endpoint = item;
			}
			else if (item.Kind == "Render" && endpoint2 == null)
			{
				endpoint2 = item;
			}
		}
		if (endpoint == null && endpoint2 == null)
		{
			result.Message = "未找到 VB-Audio Virtual Cable 虚拟声卡，请先安装「虚拟声卡」文件夹里的驱动";
			return result;
		}
		string text = "";
		if (endpoint != null)
		{
			int num = WriteDesc(endpoint, micName);
			if (num != 0)
			{
				object obj = text;
				text = string.Concat(obj, "虚拟麦克风写入失败(错误码 ", num, ")");
			}
		}
		else
		{
			text += "未找到虚拟麦克风端点(CABLE Output)";
		}
		if (endpoint2 != null)
		{
			int num2 = WriteDesc(endpoint2, outName);
			if (num2 != 0)
			{
				object obj2 = text;
				text = string.Concat(obj2, (text.Length > 0) ? "；" : "", "播放端写入失败(错误码 ", num2, ")");
			}
		}
		else
		{
			text = text + ((text.Length > 0) ? "；" : "") + "未找到播放端端点(CABLE Input)";
		}
		if (text.Length > 0)
		{
			result.Message = text;
			return result;
		}
		result.Ok = true;
		result.Message = "已改名为：虚拟麦克风「" + micName + "」，播放端「" + outName + "」";
		return result;
	}

	public static bool IsElevated()
	{
		try
		{
			using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
			return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	public static int RunCli(string[] args)
	{
		string micName = ((args.Length > 1) ? args[1] : "");
		string outName = ((args.Length > 2) ? args[2] : "");
		RenameResult renameResult;
		try
		{
			renameResult = Apply(micName, outName);
		}
		catch (Exception ex)
		{
			renameResult = new RenameResult
			{
				Ok = false,
				Message = ex.Message
			};
		}
		try
		{
			string text = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "数据");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			File.WriteAllText(Path.Combine(text, "虚拟声卡改名结果.txt"), (renameResult.Ok ? "OK|" : "ERR|") + renameResult.Message, Encoding.UTF8);
		}
		catch
		{
		}
		if (!renameResult.Ok)
		{
			return 1;
		}
		return 0;
	}
}
public class MainForm : Form
{
	private class AdSlotData
	{
		public string Text = "";

		public string Url = "";

		public Image Image;
	}

	private const string AppVersion = "v4.0";

	private const string AuthorName = "芥末（个人开发者）";

	private const string SiteUrl = "https://jiemoai.work";

	private const string AuthorQQ = "1057787214";

	private const int HOTKEY_ID = 19778;

	private const int WM_HOTKEY = 786;

	private const int WM_NCHITTEST = 132;

	private const int WM_NCLBUTTONDOWN = 161;

	private const int HTCAPTION = 2;

	private const uint MOD_CONTROL = 2u;

	private const uint MOD_ALT = 1u;

	private const uint MOD_SHIFT = 4u;

	private const uint MOD_WIN = 8u;

	private const uint MOD_NOREPEAT = 16384u;

	private readonly string AppDir = Application.StartupPath;

	private readonly string ConfigPath;

	private readonly string EnginePy;

	private readonly string EngineScript;

	private Dictionary<string, string> cfg;

	private Process engineProc;

	private Process exProc;

	private bool engineStarting;

	private bool devicesLoaded;

	private string deviceFingerprint = "";

	private FxButton btnRefresh;

	private Label lblEngine;

	private FxButton btnEngine;

	private FxCanvas canvas;

	private FxCombo cboTheme;

	private Panel titleBar;

	private FxButton btnMin;

	private FxButton btnClose;

	private Label titleBarLabel;

	private bool fillingTheme;

	private TextBox txtRef;

	private FxCombo cboEngine;

	private FxCombo cboVcPreset;

	private FxButton btnSwitchRef;

	private FxCombo cboVoice;

	private FxButton btnAdvanced;

	private FxGroup grpParam;

	private FxGroup grpCtl;

	private Label lblChunk;

	private Label lblOverlap;

	private Label lblMonRow;

	private Label lblEnvHint;

	private Label lblFooter;

	private Panel pnlAd;

	private Panel pnlAdA;

	private Panel pnlAdB;

	private PictureBox picAdA;

	private PictureBox picAdB;

	private Label lblAdA;

	private Label lblAdB;

	private string adUrlA = "";

	private string adUrlB = "";

	private System.Windows.Forms.Timer adTimer;

	private System.Windows.Forms.Timer adCarouselTimer;

	private Button btnAd;

	private List<AdSlotData> adSlides = new List<AdSlotData>();

	private int adSlideIndex;

	private string adButtonText = "查看详情";

	private Button btnAdCloseA;

	private Button btnAdCloseB;

	private bool adClosedThisRun;

	private FxButton btnAbout;

	private FxButton btnSite;

	private string resolvedLoaderDir;

	private string resolvedModelDir;

	private string resolvedUvrDir;

	private bool advancedVisible;

	private bool voiceLoading;

	private string calibPath = "";

	private string loaderDir = "";

	private FxButton btnBrowseRef;

	private Label lblRefHint;

	private TextBox txtLoader;

	private FxButton btnDetectLoader;

	private Label lblLoaderResult;

	private FxCombo cboSlot;

	private int selectedSlotIdx = -1;

	private TextBox txtCalibTarget;

	private FxButton btnBrowseTarget;

	private TextBox txtScript;

	private Label lblScriptStatus;

	private FxButton btnTranscribe;

	private Label lblCalibMic;

	private NumericUpDown nudCalibSec;

	private NumericUpDown nudClipSec;

	private bool calibSync;

	private FxButton btnRecord;

	private Label lblRecordStatus;

	private FxButton btnRunCalib;

	private FxButton btnClearCalib;

	private Label lblDelta;

	private Label lblCalibState;

	private string calibTargetPath = "";

	private string calibUserPath = "";

	private bool calibBusy;

	private bool calibDetected;

	private DateTime lastDetectTry = DateTime.MinValue;

	private bool slotSelecting;

	private FxCombo cboInput;

	private FxCombo cboMonitor;

	private FxCombo cboCable;

	private FxCheckBox chkMonitor;

	private FxCheckBox chkCable;

	private FxTrackBar tbTau;

	private NumericUpDown nudChunk;

	private NumericUpDown nudOverlap;

	private NumericUpDown nudGain;

	private Label lblTauVal;

	private FxButton btnStart;

	private FxButton btnStop;

	private MeterPanel mtrIn;

	private MeterPanel mtrOut;

	private Label lblStatus;

	private Label lblInfer;

	private Panel pageMain;

	private Panel pagePeer;

	private Panel pageVc;

	private Panel pageCal;

	private FxButton[] navBtns;

	private int[] navPages = new int[2] { 0, 2 };

	private FxButton btnExtract;

	private int activePage;

	private Thread bgPoll;

	private volatile bool pollRunning;

	private TextBox txtVcMic;

	private TextBox txtVcOut;

	private FxButton btnVcApply;

	private FxButton btnVcReset;

	private Label lblVcStatus;

	private bool vcRenaming;

	private FxCombo cboPeerIn;

	private FxCombo cboPeerOut;

	private NumericUpDown nudPeerSec;

	private FxCheckBox chkUsePeerVoice;

	private FxCheckBox chkPeerConvert;

	private FxButton btnCapturePeer;

	private FxButton btnStopPeer;

	private Label lblPeerStatus;

	private FxCombo cboPeerSpeaker;

	private FxCombo cboMonSource;

	private FxButton btnMonTest;

	private Label lblMonStatus;

	private bool monitorRunning;

	private uint hkMods = 3u;

	private uint hkVk = 71u;

	private bool hotkeyCapturing;

	private Label lblHotkey;

	private FxButton btnEditHotkey;

	private FxButton btnHkDefault;

	private bool fillingSpeakers;

	private bool hotkeyRegistered;

	private bool capturingPeer;

	private bool peerRunning;

	private bool mainRunning;

	private string peerInferMs = "0";

	private string peerCapturedPath = "";

	private string peerNote = "";

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	public MainForm()
	{
		ConfigPath = Path.Combine(AppDir, "数据", "config.ini");
		EnginePy = Path.Combine(AppDir, "音色引擎", "py", "python.exe");
		EngineScript = Path.Combine(AppDir, "音色引擎", "vc_server.py");
		cfg = Ini.Read(ConfigPath);
		peerCapturedPath = CfgGet("peer_captured", "");
		calibPath = CfgGet("calib_path", "");
		if (calibPath.Length > 0 && !File.Exists(calibPath))
		{
			calibPath = "";
		}
		calibTargetPath = CfgGet("calib_target", "");
		if (calibTargetPath.Length > 0 && !File.Exists(calibTargetPath))
		{
			calibTargetPath = "";
		}
		loaderDir = ResolveLoaderDir();
		if (loaderDir.Length > 0 && !Directory.Exists(loaderDir))
		{
			loaderDir = "";
		}
		selectedSlotIdx = (int.TryParse(CfgGet("loader_slot", "-1"), out var result) ? result : (-1));
		hkMods = (uint.TryParse(CfgGet("hk_mods", "3"), out var result2) ? result2 : 3u);
		hkVk = (uint.TryParse(CfgGet("hk_key", "71"), out var result3) ? result3 : 71u);
		KeyPreview = true;
		if (peerCapturedPath.Length > 0 && !File.Exists(peerCapturedPath))
		{
			peerCapturedPath = "";
		}
		Themes.Use(Themes.Find(CfgGet("theme", "赛博霓虹")));
		Text = "麦克风美声 · 实时音色转换";
		try
		{
			base.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch
		{
		}
		Width = 780;
		Height = 740;
		MinimumSize = new Size(720, 740);
		StartPosition = FormStartPosition.CenterScreen;
		Font = UiFonts.Normal;
		FormBorderStyle = FormBorderStyle.None;
		ControlBox = false;
		BackColor = Themes.Cur.BgBottom;
		BuildUi();
		BuildTitleBar();
		SetupAnchors();
		ApplyTheme();
		RefreshCalibUi();
		LoadPeerSpeakersFromCfg();
		RefreshHotkeyLabel();
		pollRunning = true;
		bgPoll = new Thread(PollLoop);
		bgPoll.IsBackground = true;
		bgPoll.Start();
		Shown += (object param0, EventArgs param1) =>
		{
			if (!ShowDisclaimer(requireAgree: true))
			{
				Close();
				return;
			}
			try
			{
				LoadVoiceList();
			}
			catch
			{
			}
			RefreshEnvHint();
			StartEngine();
			StartAdLoad();
			try
			{
				adTimer = new System.Windows.Forms.Timer();
				adTimer.Interval = 60000;
				adTimer.Tick += (object obj3, EventArgs e) =>
				{
					StartAdLoad();
				};
				adTimer.Start();
			}
			catch
			{
			}
		};
		Activated += (object param0, EventArgs param1) =>
		{
			CheckRefHandoff();
			RefreshEnvHint();
		};
		FormClosing += (object param0, FormClosingEventArgs param1) =>
		{
			pollRunning = false;
			SaveConfig();
			try
			{
				Http.Post("http://127.0.0.1:1240/stop", "{}", 1000);
			}
			catch
			{
			}
			try
			{
				Http.Post("http://127.0.0.1:1240/peer/stop", "{}", 1000);
			}
			catch
			{
			}
			try
			{
				Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 1000);
			}
			catch
			{
			}
			KillEngineTree();
		};
	}

	private void BuildTitleBar()
	{
		titleBar = new Panel();
		titleBar.Dock = DockStyle.Top;
		titleBar.Height = 38;
		titleBar.BackColor = Color.Transparent;
		titleBar.MouseDown += TitleBarDrag;
		try
		{
			PictureBox picTitleIcon = new PictureBox();
			picTitleIcon.Size = new Size(22, 22);
			picTitleIcon.Location = new Point(12, 7);
			picTitleIcon.SizeMode = PictureBoxSizeMode.Zoom;
			picTitleIcon.BackColor = Color.Transparent;
			picTitleIcon.Image = base.Icon?.ToBitmap();
			picTitleIcon.MouseDown += TitleBarDrag;
			titleBar.Controls.Add(picTitleIcon);
		}
		catch
		{
		}
		titleBarLabel = new Label();
		titleBarLabel.Text = Text;
		titleBarLabel.Font = UiFonts.Bold;
		titleBarLabel.AutoSize = false;
		titleBarLabel.Location = new Point(40, 8);
		titleBarLabel.Size = new Size(500, 22);
		titleBarLabel.BackColor = Color.Transparent;
		titleBarLabel.MouseDown += TitleBarDrag;
		titleBar.Controls.Add(titleBarLabel);
		btnClose = new FxButton();
		btnClose.Text = "✕";
		btnClose.Width = 44;
		btnClose.Height = 26;
		btnClose.Dock = DockStyle.Right;
		btnClose.Margin = new Padding(8, 6, 8, 6);
		btnClose.Click += (object param0, EventArgs param1) =>
		{
			Close();
		};
		titleBar.Controls.Add(btnClose);
		btnMin = new FxButton();
		btnMin.Text = "—";
		btnMin.Width = 44;
		btnMin.Height = 26;
		btnMin.Dock = DockStyle.Right;
		btnMin.Margin = new Padding(8, 6, 0, 6);
		btnMin.Click += (object param0, EventArgs param1) =>
		{
			WindowState = FormWindowState.Minimized;
		};
		titleBar.Controls.Add(btnMin);
		titleBar.Controls.SetChildIndex(btnMin, 0);
		Controls.Add(titleBar);
	}

	private void TitleBarDrag(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			ReleaseCapture();
			SendMessage(Handle, 161, (IntPtr)2, IntPtr.Zero);
		}
	}

	private void SetupAnchors()
	{
		if (canvas != null)
		{
			canvas.Dock = DockStyle.Fill;
		}
		if (titleBar != null)
		{
			titleBar.Dock = DockStyle.Top;
		}
		AnchorTree(this);
	}

	private void AnchorTree(Control parent)
	{
		foreach (Control control in parent.Controls)
		{
			if (control.Dock != DockStyle.None)
			{
				AnchorTree(control);
				continue;
			}
			if (object.ReferenceEquals(control, btnEngine) || object.ReferenceEquals(control, btnMin) || object.ReferenceEquals(control, btnClose))
			{
				control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
			}
			else if (control is FxGroup)
			{
				control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			}
			else if (control is FxPage)
			{
				control.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			}
			else if (control is FxCombo || control is ComboBox || control is TextBox || control is MeterPanel)
			{
				control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			}
			else
			{
				control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
			}
			AnchorTree(control);
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		ApplyHotkey();
	}

	private void ApplyHotkey()
	{
		if (hotkeyRegistered)
		{
			try
			{
				UnregisterHotKey(Handle, 19778);
			}
			catch
			{
			}
			hotkeyRegistered = false;
		}
		hotkeyRegistered = false;
	}

	private string HotkeyText()
	{
		StringBuilder stringBuilder = new StringBuilder();
		if ((hkMods & 2) != 0)
		{
			stringBuilder.Append("Ctrl+");
		}
		if ((hkMods & 1) != 0)
		{
			stringBuilder.Append("Alt+");
		}
		if ((hkMods & 4) != 0)
		{
			stringBuilder.Append("Shift+");
		}
		if ((hkMods & 8) != 0)
		{
			stringBuilder.Append("Win+");
		}
		stringBuilder.Append(((Keys)hkVk).ToString());
		return stringBuilder.ToString();
	}

	private void RefreshHotkeyLabel()
	{
		if (lblHotkey != null)
		{
			lblHotkey.Text = HotkeyText();
		}
	}

	protected override void OnHandleDestroyed(EventArgs e)
	{
		try
		{
			if (hotkeyRegistered)
			{
				UnregisterHotKey(Handle, 19778);
			}
		}
		catch
		{
		}
		hotkeyRegistered = false;
		base.OnHandleDestroyed(e);
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 786 && m.WParam.ToInt32() == 19778)
		{
			BeginCapturePeer();
		}
		else if (m.Msg == 132 && WindowState != FormWindowState.Minimized)
		{
			base.WndProc(ref m);
			int num = 8;
			Point point = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, m.LParam.ToInt32() >> 16));
			bool flag = point.X < num;
			bool flag2 = point.X > ClientSize.Width - num;
			bool flag3 = point.Y < num;
			bool flag4 = point.Y > ClientSize.Height - num;
			if (flag3 && flag)
			{
				m.Result = (IntPtr)13;
			}
			else if (flag3 && flag2)
			{
				m.Result = (IntPtr)14;
			}
			else if (flag4 && flag)
			{
				m.Result = (IntPtr)16;
			}
			else if (flag4 && flag2)
			{
				m.Result = (IntPtr)17;
			}
			else if (flag)
			{
				m.Result = (IntPtr)10;
			}
			else if (flag2)
			{
				m.Result = (IntPtr)11;
			}
			else if (flag3)
			{
				m.Result = (IntPtr)12;
			}
			else if (flag4)
			{
				m.Result = (IntPtr)15;
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (hotkeyCapturing)
		{
			if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.Menu || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
			{
				e.Handled = true;
				return;
			}
			uint num = 0u;
			if (e.Control)
			{
				num |= 2;
			}
			if (e.Alt)
			{
				num |= 1;
			}
			if (e.Shift)
			{
				num |= 4;
			}
			if (num == 0)
			{
				MessageBox.Show("全局热键请至少配合 Ctrl / Alt / Shift 之一，避免和普通快捷键冲突。");
				e.Handled = true;
				return;
			}
			uint num2 = hkMods;
			uint num3 = hkVk;
			hkMods = num;
			hkVk = (uint)e.KeyCode;
			ApplyHotkey();
			if (!hotkeyRegistered)
			{
				hkMods = num2;
				hkVk = num3;
				ApplyHotkey();
				MessageBox.Show("该组合键已被其他程序占用，请换一组。");
			}
			else
			{
				SaveConfig();
			}
			hotkeyCapturing = false;
			if (btnEditHotkey != null)
			{
				btnEditHotkey.Text = "修改";
			}
			RefreshHotkeyLabel();
			e.Handled = true;
		}
		else
		{
			base.OnKeyDown(e);
		}
	}

	private string CfgGet(string k, string def)
	{
		if (!cfg.TryGetValue(k, out var value) || value == null || value.Length <= 0)
		{
			return def;
		}
		return value;
	}

	private static decimal ClampDecimal(string s, decimal def, decimal min, decimal max)
	{
		if (!decimal.TryParse(s, out var result))
		{
			result = def;
		}
		if (result < min)
		{
			result = min;
		}
		if (result > max)
		{
			result = max;
		}
		return result;
	}

	private static int ClampInt(string s, int def, int min, int max)
	{
		if (!double.TryParse(s, out var result))
		{
			result = (double)def / 100.0;
		}
		int num = (int)Math.Round(result * 100.0);
		if (num < min)
		{
			num = min;
		}
		if (num > max)
		{
			num = max;
		}
		return num;
	}

	private void BuildUi()
	{
		canvas = new FxCanvas();
		canvas.Dock = DockStyle.Fill;
		canvas.Location = new Point(0, 0);
		Controls.Add(canvas);
		Label label = new Label();
		label.Text = "实时 MeanVC2 变声：参考音频直接换音色（模型由模型装载器提供，无需校准；可随时切换音色）";
		label.Font = new Font("Microsoft YaHei", 11f, FontStyle.Bold);
		label.Location = new Point(16, 10);
		label.Size = new Size(748, 24);
		label.Tag = "title";
		label.BackColor = Color.Transparent;
		canvas.Controls.Add(label);
		lblEngine = new Label();
		lblEngine.Location = new Point(16, 42);
		lblEngine.Size = new Size(262, 20);
		lblEngine.Text = "引擎：未启动";
		lblEngine.Tag = "sub";
		lblEngine.AutoEllipsis = true;
		lblEngine.BackColor = Color.Transparent;
		canvas.Controls.Add(lblEngine);
		Label label2 = new Label();
		label2.Text = "皮肤：";
		label2.Location = new Point(290, 44);
		label2.Size = new Size(44, 18);
		label2.Tag = "sub";
		label2.BackColor = Color.Transparent;
		canvas.Controls.Add(label2);
		cboTheme = new FxCombo();
		cboTheme.Location = new Point(336, 42);
		cboTheme.Size = new Size(268, 23);
		fillingTheme = true;
		for (int i = 0; i < Themes.All.Length; i++)
		{
			cboTheme.Items.Add(Themes.All[i].Name);
		}
		cboTheme.SelectedIndex = Themes.Find(Themes.Cur.Name);
		fillingTheme = false;
		cboTheme.SelectedIndexChanged += OnThemeChanged;
		canvas.Controls.Add(cboTheme);
		btnEngine = new FxButton();
		btnEngine.Text = "启动引擎";
		btnEngine.Location = new Point(656, 40);
		btnEngine.Size = new Size(110, 28);
		btnEngine.Click += (object param0, EventArgs param1) =>
		{
			ToggleEngine();
		};
		canvas.Controls.Add(btnEngine);
		string[] array = new string[2] { "主通道", "虚拟声卡" };
		navBtns = new FxButton[2];
		navPages = new int[2] { 0, 2 };
		int[] array2 = new int[2] { 110, 120 };
		int num = 16;
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			FxButton fxButton = new FxButton();
			fxButton.Text = array[num2];
			fxButton.Size = new Size(array2[num2], 28);
			fxButton.Location = new Point(num, 74);
			int pi = navPages[num2];
			fxButton.Click += (object param0, EventArgs param1) =>
			{
				SwitchPage(pi);
			};
			canvas.Controls.Add(fxButton);
			navBtns[num2] = fxButton;
			num += fxButton.Width + 10;
		}
		btnExtract = new FxButton();
		btnExtract.Text = "音色提取器";
		btnExtract.Location = new Point(num + 14, 74);
		btnExtract.Size = new Size(120, 28);
		btnExtract.Click += (object param0, EventArgs param1) =>
		{
			LaunchExtractor();
		};
		canvas.Controls.Add(btnExtract);
		pageMain = new FxPage();
		pageMain.Location = new Point(16, 108);
		pageMain.Size = new Size(748, 478);
		pageMain.BackColor = Color.Transparent;
		canvas.Controls.Add(pageMain);
		pagePeer = new FxPage();
		pagePeer.Location = new Point(16, 108);
		pagePeer.Size = new Size(748, 478);
		pagePeer.BackColor = Color.Transparent;
		pagePeer.Visible = false;
		canvas.Controls.Add(pagePeer);
		pageVc = new FxPage();
		pageVc.Location = new Point(16, 108);
		pageVc.Size = new Size(748, 478);
		pageVc.BackColor = Color.Transparent;
		pageVc.Visible = false;
		canvas.Controls.Add(pageVc);
		pageCal = new FxPage();
		pageCal.Location = new Point(16, 108);
		pageCal.Size = new Size(748, 478);
		pageCal.BackColor = Color.Transparent;
		pageCal.Visible = false;
		canvas.Controls.Add(pageCal);
		lblFooter = new Label();
		lblFooter.Location = new Point(16, 672);
		lblFooter.Size = new Size(540, 18);
		lblFooter.Tag = "sub";
		lblFooter.BackColor = Color.Transparent;
		lblFooter.AutoEllipsis = true;
		lblFooter.Text = "作者：芥末（个人开发者） · 官网：jiemoai.work · v4.0";
		canvas.Controls.Add(lblFooter);
		btnAbout = new FxButton();
		btnAbout.Text = "关于/条款";
		btnAbout.Location = new Point(562, 668);
		btnAbout.Size = new Size(92, 26);
		btnAbout.Click += (object param0, EventArgs param1) =>
		{
			ShowDisclaimer(requireAgree: false);
		};
		canvas.Controls.Add(btnAbout);
		btnSite = new FxButton();
		btnSite.Text = "访问官网";
		btnSite.Location = new Point(662, 668);
		btnSite.Size = new Size(96, 26);
		btnSite.Click += (object param0, EventArgs param1) =>
		{
			OpenExternal("https://jiemoai.work");
		};
		canvas.Controls.Add(btnSite);
		BuildAdBand();
		try
		{
			pnlAd.BringToFront();
			lblFooter.BringToFront();
			btnAbout.BringToFront();
			btnSite.BringToFront();
		}
		catch
		{
		}
		FxGroup fxGroup = new FxGroup();
		fxGroup.Text = "① 目标音色（选好音色后点「应用音色」）";
		fxGroup.Location = new Point(0, 12);
		fxGroup.Size = new Size(748, 86);
		pageMain.Controls.Add(fxGroup);
		txtRef = new TextBox();
		txtRef.Location = new Point(12, 34);
		txtRef.Size = new Size(520, 23);
		txtRef.Text = CfgGet("ref_path", "");
		txtRef.Visible = false;
		fxGroup.Controls.Add(txtRef);
		cboVoice = new FxCombo();
		cboVoice.Location = new Point(12, 34);
		cboVoice.Size = new Size(520, 24);
		cboVoice.SelectedIndexChanged += OnVoiceSelected;
		fxGroup.Controls.Add(cboVoice);
		btnSwitchRef = new FxButton();
		btnSwitchRef.Text = "应用音色";
		btnSwitchRef.Location = new Point(538, 32);
		btnSwitchRef.Size = new Size(86, 26);
		btnSwitchRef.Click += SwitchReference;
		fxGroup.Controls.Add(btnSwitchRef);
		btnBrowseRef = new FxButton();
		btnBrowseRef.Text = "选择wav…";
		btnBrowseRef.Location = new Point(630, 32);
		btnBrowseRef.Size = new Size(106, 26);
		btnBrowseRef.Click += BrowseRef;
		fxGroup.Controls.Add(btnBrowseRef);
		lblRefHint = new Label();
		lblRefHint.Text = "选好音色 →「应用音色」→「开始变声」；在微信/游戏里把麦克风选成「美声」即可。外放耳返会回声，建议戴耳机。";
		lblRefHint.Location = new Point(12, 60);
		lblRefHint.Size = new Size(724, 18);
		lblRefHint.Tag = "sub";
		lblRefHint.BackColor = Color.Transparent;
		fxGroup.Controls.Add(lblRefHint);
		FxGroup fxGroup2 = new FxGroup();
		fxGroup2.Text = "音频设备";
		fxGroup2.Location = new Point(0, 106);
		fxGroup2.Size = new Size(748, 156);
		pageMain.Controls.Add(fxGroup2);
		Label label3 = new Label();
		label3.Text = "麦克风输入：";
		label3.Location = new Point(12, 28);
		label3.Size = new Size(108, 24);
		label3.BackColor = Color.Transparent;
		fxGroup2.Controls.Add(label3);
		cboInput = new FxCombo();
		cboInput.Location = new Point(124, 26);
		cboInput.Size = new Size(612, 24);
		AttachDeviceRefresh(cboInput);
		fxGroup2.Controls.Add(cboInput);
		Label label4 = new Label();
		label4.Text = "耳返输出：";
		label4.Location = new Point(12, 64);
		label4.Size = new Size(108, 24);
		label4.BackColor = Color.Transparent;
		fxGroup2.Controls.Add(label4);
		chkMonitor = new FxCheckBox();
		chkMonitor.Text = "";
		chkMonitor.Location = new Point(124, 63);
		chkMonitor.Size = new Size(40, 24);
		chkMonitor.Checked = CfgGet("monitor_on", "true") != "false";
		fxGroup2.Controls.Add(chkMonitor);
		cboMonitor = new FxCombo();
		cboMonitor.Location = new Point(212, 62);
		cboMonitor.Size = new Size(524, 24);
		AttachDeviceRefresh(cboMonitor);
		fxGroup2.Controls.Add(cboMonitor);
		Label label5 = new Label();
		label5.Text = "虚拟麦克风：";
		label5.Location = new Point(12, 100);
		label5.Size = new Size(108, 24);
		label5.BackColor = Color.Transparent;
		fxGroup2.Controls.Add(label5);
		chkCable = new FxCheckBox();
		chkCable.Text = "";
		chkCable.Location = new Point(124, 99);
		chkCable.Size = new Size(40, 24);
		chkCable.Checked = CfgGet("cable_on", "true") != "false";
		fxGroup2.Controls.Add(chkCable);
		cboCable = new FxCombo();
		cboCable.Location = new Point(212, 98);
		cboCable.Size = new Size(524, 24);
		AttachDeviceRefresh(cboCable);
		fxGroup2.Controls.Add(cboCable);
		lblChunk = new Label();
		lblChunk.Text = "低延迟分块：";
		lblChunk.Location = new Point(12, 136);
		lblChunk.Size = new Size(108, 24);
		lblChunk.BackColor = Color.Transparent;
		lblChunk.Visible = false;
		fxGroup2.Controls.Add(lblChunk);
		nudChunk = new NumericUpDown();
		nudChunk.Location = new Point(124, 134);
		nudChunk.Size = new Size(64, 23);
		nudChunk.Minimum = 0.05m;
		nudChunk.Maximum = 0.25m;
		nudChunk.DecimalPlaces = 2;
		nudChunk.Increment = 0.01m;
		if (!decimal.TryParse(CfgGet("chunk_sec", "0.10"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || result < 0.05m || result > 0.25m)
		{
			result = 0.10m;
		}
		nudChunk.Value = result;
		nudChunk.Visible = false;
		fxGroup2.Controls.Add(nudChunk);
		lblOverlap = new Label();
		lblOverlap.Text = "重叠（秒）：";
		lblOverlap.Location = new Point(204, 136);
		lblOverlap.Size = new Size(96, 24);
		lblOverlap.BackColor = Color.Transparent;
		lblOverlap.Visible = false;
		fxGroup2.Controls.Add(lblOverlap);
		nudOverlap = new NumericUpDown();
		nudOverlap.Location = new Point(300, 134);
		nudOverlap.Size = new Size(64, 23);
		nudOverlap.Minimum = 0.00m;
		nudOverlap.Maximum = 0.08m;
		nudOverlap.DecimalPlaces = 2;
		nudOverlap.Increment = 0.01m;
		if (!decimal.TryParse(CfgGet("overlap_sec", "0.02"), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || result2 < 0.0m || result2 > 0.08m)
		{
			result2 = 0.02m;
		}
		nudOverlap.Value = result2;
		nudOverlap.Visible = false;
		fxGroup2.Controls.Add(nudOverlap);
		btnRefresh = new FxButton();
		btnRefresh.Text = "刷新设备";
		btnRefresh.Location = new Point(430, 132);
		btnRefresh.Size = new Size(116, 26);
		btnRefresh.Click += (object param0, EventArgs param1) =>
		{
			LoadDevicesPreserving(preserve: true);
		};
		fxGroup2.Controls.Add(btnRefresh);
		grpParam = new FxGroup();
		grpParam.Text = "转换参数（高级）";
		grpParam.Location = new Point(0, 264);
		grpParam.Size = new Size(748, 88);
		pageMain.Controls.Add(grpParam);
		grpParam.Visible = false;
		Label label6 = new Label();
		label6.Text = "音色贴合度：";
		label6.Location = new Point(12, 30);
		label6.Size = new Size(80, 20);
		label6.BackColor = Color.Transparent;
		grpParam.Controls.Add(label6);
		tbTau = new FxTrackBar();
		tbTau.Location = new Point(96, 26);
		tbTau.Size = new Size(360, 30);
		tbTau.Minimum = 10;
		tbTau.Maximum = 50;
		tbTau.Value = ClampInt(CfgGet("tau", "0.3"), 30, 10, 50);
		tbTau.Scroll += (object param0, EventArgs param1) =>
		{
			lblTauVal.Text = ((double)tbTau.Value / 100.0).ToString("0.00");
		};
		grpParam.Controls.Add(tbTau);
		lblTauVal = new Label();
		lblTauVal.Location = new Point(468, 30);
		lblTauVal.Size = new Size(60, 20);
		lblTauVal.Text = ((double)tbTau.Value / 100.0).ToString("0.00");
		lblTauVal.BackColor = Color.Transparent;
		grpParam.Controls.Add(lblTauVal);
		Label label7 = new Label();
		label7.Text = "输出增益：";
		label7.Location = new Point(12, 62);
		label7.Size = new Size(80, 20);
		label7.BackColor = Color.Transparent;
		grpParam.Controls.Add(label7);
		nudGain = new NumericUpDown();
		nudGain.Location = new Point(96, 60);
		nudGain.Size = new Size(70, 23);
		nudGain.Minimum = 0.5m;
		nudGain.Maximum = 1.5m;
		nudGain.DecimalPlaces = 2;
		nudGain.Increment = 0.05m;
		nudGain.Value = ClampDecimal(CfgGet("gain", "1.0"), 1.0m, 0.5m, 1.5m);
		grpParam.Controls.Add(nudGain);
		Label label8 = new Label();
		label8.Text = "实时引擎：";
		label8.Location = new Point(250, 62);
		label8.Size = new Size(78, 20);
		label8.BackColor = Color.Transparent;
		grpParam.Controls.Add(label8);
		cboEngine = new FxCombo();
		cboEngine.Location = new Point(330, 60);
		cboEngine.Size = new Size(190, 24);
		MonSourceItem monSourceItem = new MonSourceItem();
		monSourceItem.Value = "dsp";
		monSourceItem.Text = "DSP（校准差值·低延迟）";
		MonSourceItem monSourceItem2 = new MonSourceItem();
		monSourceItem2.Value = "meanvc2";
		monSourceItem2.Text = "MeanVC2（模型装载器）";
		cboEngine.Items.Add(monSourceItem);
		cboEngine.Items.Add(monSourceItem2);
		cboEngine.SelectedItem = ((CfgGet("realtime_engine", "dsp") == "meanvc2") ? monSourceItem2 : monSourceItem);
		grpParam.Controls.Add(cboEngine);
		Label label9 = new Label();
		label9.Text = "档位：";
		label9.Location = new Point(536, 62);
		label9.Size = new Size(48, 20);
		label9.BackColor = Color.Transparent;
		grpParam.Controls.Add(label9);
		cboVcPreset = new FxCombo();
		cboVcPreset.Location = new Point(584, 60);
		cboVcPreset.Size = new Size(150, 24);
		MonSourceItem monSourceItem3 = new MonSourceItem();
		monSourceItem3.Value = "120ms";
		monSourceItem3.Text = "120ms（推荐）";
		MonSourceItem monSourceItem4 = new MonSourceItem();
		monSourceItem4.Value = "40ms";
		monSourceItem4.Text = "40ms（更低延迟）";
		cboVcPreset.Items.Add(monSourceItem3);
		cboVcPreset.Items.Add(monSourceItem4);
		cboVcPreset.SelectedItem = ((CfgGet("vc_preset", "120ms") == "40ms") ? monSourceItem4 : monSourceItem3);
		grpParam.Controls.Add(cboVcPreset);
		grpCtl = new FxGroup();
		grpCtl.Text = "控制";
		grpCtl.Location = new Point(0, 270);
		grpCtl.Size = new Size(748, 168);
		pageMain.Controls.Add(grpCtl);
		lblEnvHint = new Label();
		lblEnvHint.Location = new Point(16, 444);
		lblEnvHint.Size = new Size(724, 20);
		lblEnvHint.Tag = "sub";
		lblEnvHint.BackColor = Color.Transparent;
		lblEnvHint.AutoEllipsis = true;
		lblEnvHint.Text = "";
		lblEnvHint.Cursor = Cursors.Hand;
		lblEnvHint.Click += (object param0, EventArgs param1) =>
		{
			OnEnvHintClick();
		};
		pageMain.Controls.Add(lblEnvHint);
		btnStart = new FxButton();
		btnStart.Text = "开始变声";
		btnStart.Location = new Point(12, 30);
		btnStart.Size = new Size(120, 34);
		btnStart.Primary = true;
		btnStart.Click += StartVc;
		grpCtl.Controls.Add(btnStart);
		btnStop = new FxButton();
		btnStop.Text = "停止";
		btnStop.Location = new Point(144, 30);
		btnStop.Size = new Size(90, 34);
		btnStop.Click += StopVc;
		grpCtl.Controls.Add(btnStop);
		Label label10 = new Label();
		label10.Text = "输入电平";
		label10.Location = new Point(260, 14);
		label10.Size = new Size(70, 18);
		label10.Tag = "sub";
		label10.BackColor = Color.Transparent;
		grpCtl.Controls.Add(label10);
		mtrIn = new MeterPanel();
		mtrIn.Location = new Point(260, 34);
		mtrIn.Size = new Size(220, 18);
		grpCtl.Controls.Add(mtrIn);
		Label label11 = new Label();
		label11.Text = "输出电平";
		label11.Location = new Point(496, 14);
		label11.Size = new Size(70, 18);
		label11.Tag = "sub";
		label11.BackColor = Color.Transparent;
		grpCtl.Controls.Add(label11);
		mtrOut = new MeterPanel();
		mtrOut.Location = new Point(496, 34);
		mtrOut.Size = new Size(220, 18);
		grpCtl.Controls.Add(mtrOut);
		lblMonRow = new Label();
		lblMonRow.Text = "耳返测试：";
		lblMonRow.Location = new Point(12, 80);
		lblMonRow.Size = new Size(108, 24);
		lblMonRow.BackColor = Color.Transparent;
		lblMonRow.Visible = false;
		grpCtl.Controls.Add(lblMonRow);
		cboMonSource = new FxCombo();
		cboMonSource.Location = new Point(124, 78);
		cboMonSource.Size = new Size(180, 24);
		MonSourceItem monSourceItem5 = new MonSourceItem();
		monSourceItem5.Value = "raw";
		monSourceItem5.Text = "干声本人嗓音";
		MonSourceItem monSourceItem6 = new MonSourceItem();
		monSourceItem6.Value = "convert";
		monSourceItem6.Text = "转换后音色";
		cboMonSource.Items.Add(monSourceItem5);
		cboMonSource.Items.Add(monSourceItem6);
		bool flag = CfgGet("monitor_source", "raw") == "raw";
		cboMonSource.SelectedItem = (flag ? monSourceItem5 : monSourceItem6);
		cboMonSource.Visible = false;
		grpCtl.Controls.Add(cboMonSource);
		btnMonTest = new FxButton();
		btnMonTest.Text = "开始耳返测试";
		btnMonTest.Location = new Point(316, 76);
		btnMonTest.Size = new Size(150, 26);
		btnMonTest.Click += ToggleMonitor;
		btnMonTest.Visible = false;
		grpCtl.Controls.Add(btnMonTest);
		lblMonStatus = new Label();
		lblMonStatus.Location = new Point(478, 80);
		lblMonStatus.Size = new Size(260, 20);
		lblMonStatus.Visible = false;
		lblMonStatus.Tag = "sub";
		lblMonStatus.BackColor = Color.Transparent;
		lblMonStatus.AutoEllipsis = true;
		grpCtl.Controls.Add(lblMonStatus);
		lblStatus = new Label();
		lblStatus.Location = new Point(12, 116);
		lblStatus.Size = new Size(496, 20);
		lblStatus.Text = "就绪";
		lblStatus.BackColor = Color.Transparent;
		grpCtl.Controls.Add(lblStatus);
		lblInfer = new Label();
		lblInfer.Location = new Point(512, 116);
		lblInfer.Size = new Size(224, 20);
		lblInfer.Text = "";
		lblInfer.Tag = "sub";
		lblInfer.BackColor = Color.Transparent;
		grpCtl.Controls.Add(lblInfer);
		btnAdvanced = new FxButton();
		btnAdvanced.Text = "高级设置 ▸";
		btnAdvanced.Location = new Point(630, 136);
		btnAdvanced.Size = new Size(104, 24);
		btnAdvanced.Click += (object param0, EventArgs param1) =>
		{
			ToggleAdvanced();
		};
		btnAdvanced.Visible = false;
		grpCtl.Controls.Add(btnAdvanced);
		FxGroup fxGroup3 = new FxGroup();
		fxGroup3.Text = "对方音色 · 双向（按热键随时抓取对方音色）";
		fxGroup3.Location = new Point(0, 12);
		fxGroup3.Size = new Size(748, 250);
		pagePeer.Controls.Add(fxGroup3);
		Label label12 = new Label();
		label12.Text = "对方声音来源：";
		label12.Location = new Point(12, 29);
		label12.Size = new Size(100, 20);
		label12.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(label12);
		cboPeerIn = new FxCombo();
		cboPeerIn.Location = new Point(124, 26);
		cboPeerIn.Size = new Size(190, 24);
		AttachDeviceRefresh(cboPeerIn);
		fxGroup3.Controls.Add(cboPeerIn);
		Label label13 = new Label();
		label13.Text = "播放到：";
		label13.Location = new Point(326, 29);
		label13.Size = new Size(56, 20);
		label13.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(label13);
		cboPeerOut = new FxCombo();
		cboPeerOut.Location = new Point(388, 26);
		cboPeerOut.Size = new Size(170, 24);
		AttachDeviceRefresh(cboPeerOut);
		fxGroup3.Controls.Add(cboPeerOut);
		Label label14 = new Label();
		label14.Text = "抓取秒数：";
		label14.Location = new Point(570, 29);
		label14.Size = new Size(70, 20);
		label14.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(label14);
		nudPeerSec = new NumericUpDown();
		nudPeerSec.Location = new Point(644, 26);
		nudPeerSec.Size = new Size(62, 23);
		nudPeerSec.Minimum = 2.0m;
		nudPeerSec.Maximum = 8.0m;
		nudPeerSec.DecimalPlaces = 1;
		nudPeerSec.Increment = 0.5m;
		nudPeerSec.Value = ClampDecimal(CfgGet("peer_seconds", "4.0"), 4.0m, 2.0m, 8.0m);
		fxGroup3.Controls.Add(nudPeerSec);
		chkUsePeerVoice = new FxCheckBox();
		chkUsePeerVoice.Text = "我→对方：我方输出改用抓到的对方音色";
		chkUsePeerVoice.Location = new Point(12, 58);
		chkUsePeerVoice.Size = new Size(724, 24);
		chkUsePeerVoice.Checked = CfgGet("use_peer_voice", "false") == "true";
		fxGroup3.Controls.Add(chkUsePeerVoice);
		chkPeerConvert = new FxCheckBox();
		chkPeerConvert.Text = "对方→我：对方声音转成上方目标音色后播放到耳机";
		chkPeerConvert.Location = new Point(12, 92);
		chkPeerConvert.Size = new Size(724, 24);
		chkPeerConvert.Checked = CfgGet("peer_convert", "false") == "true";
		fxGroup3.Controls.Add(chkPeerConvert);
		btnCapturePeer = new FxButton();
		btnCapturePeer.Text = "立即抓取对方音色";
		btnCapturePeer.Location = new Point(12, 120);
		btnCapturePeer.Size = new Size(220, 30);
		btnCapturePeer.Click += (object param0, EventArgs param1) =>
		{
			BeginCapturePeer();
		};
		fxGroup3.Controls.Add(btnCapturePeer);
		btnStopPeer = new FxButton();
		btnStopPeer.Text = "停止对方变声";
		btnStopPeer.Location = new Point(242, 120);
		btnStopPeer.Size = new Size(110, 30);
		btnStopPeer.Click += (object param0, EventArgs param1) =>
		{
			StopPeer();
		};
		fxGroup3.Controls.Add(btnStopPeer);
		Label label15 = new Label();
		label15.Text = "说话人：";
		label15.Location = new Point(364, 126);
		label15.Size = new Size(56, 20);
		label15.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(label15);
		cboPeerSpeaker = new FxCombo();
		cboPeerSpeaker.Location = new Point(422, 120);
		cboPeerSpeaker.Size = new Size(300, 24);
		cboPeerSpeaker.SelectedIndexChanged += OnSpeakerChanged;
		fxGroup3.Controls.Add(cboPeerSpeaker);
		Label label16 = new Label();
		label16.Text = "抓取热键：";
		label16.Location = new Point(12, 160);
		label16.Size = new Size(100, 20);
		label16.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(label16);
		lblHotkey = new Label();
		lblHotkey.Location = new Point(124, 158);
		lblHotkey.Size = new Size(160, 24);
		lblHotkey.BackColor = Color.Transparent;
		fxGroup3.Controls.Add(lblHotkey);
		btnEditHotkey = new FxButton();
		btnEditHotkey.Text = "修改";
		btnEditHotkey.Location = new Point(296, 156);
		btnEditHotkey.Size = new Size(90, 26);
		btnEditHotkey.Click += (object param0, EventArgs param1) =>
		{
			hotkeyCapturing = true;
			btnEditHotkey.Text = "按组合键…";
			if (lblHotkey != null)
			{
				lblHotkey.Text = "…";
			}
		};
		fxGroup3.Controls.Add(btnEditHotkey);
		btnHkDefault = new FxButton();
		btnHkDefault.Text = "恢复默认";
		btnHkDefault.Location = new Point(396, 156);
		btnHkDefault.Size = new Size(100, 26);
		btnHkDefault.Click += (object param0, EventArgs param1) =>
		{
			hkMods = 3u;
			hkVk = 71u;
			ApplyHotkey();
			SaveConfig();
			RefreshHotkeyLabel();
		};
		fxGroup3.Controls.Add(btnHkDefault);
		lblPeerStatus = new Label();
		lblPeerStatus.Location = new Point(12, 196);
		lblPeerStatus.Size = new Size(724, 36);
		lblPeerStatus.Tag = "sub";
		lblPeerStatus.BackColor = Color.Transparent;
		lblPeerStatus.AutoEllipsis = true;
		lblPeerStatus.Text = "对方音色：未抓取";
		fxGroup3.Controls.Add(lblPeerStatus);
		FxGroup fxGroup4 = new FxGroup();
		fxGroup4.Text = "虚拟声卡改名（VB-Audio Virtual Cable）";
		fxGroup4.Location = new Point(0, 12);
		fxGroup4.Size = new Size(748, 246);
		pageVc.Controls.Add(fxGroup4);
		Label label17 = new Label();
		label17.Text = "只改 Windows 显示的设备名（系统音量、游戏、语音软件），立即生效；VB-Audio 控制面板内部仍是 CABLE。";
		label17.Location = new Point(12, 26);
		label17.Size = new Size(672, 20);
		label17.Tag = "sub";
		label17.BackColor = Color.Transparent;
		fxGroup4.Controls.Add(label17);
		Label label18 = new Label();
		label18.Text = "虚拟麦克风名称（对方 / 游戏里看到的麦克风，对应 CABLE Output）：";
		label18.Location = new Point(12, 56);
		label18.Size = new Size(620, 20);
		label18.BackColor = Color.Transparent;
		fxGroup4.Controls.Add(label18);
		txtVcMic = new TextBox();
		txtVcMic.Location = new Point(12, 80);
		txtVcMic.Size = new Size(520, 23);
		txtVcMic.MaxLength = 24;
		fxGroup4.Controls.Add(txtVcMic);
		Label label19 = new Label();
		label19.Text = "播放端名称（变声结果输出到它，对应 CABLE Input）：";
		label19.Location = new Point(12, 114);
		label19.Size = new Size(620, 20);
		label19.BackColor = Color.Transparent;
		fxGroup4.Controls.Add(label19);
		txtVcOut = new TextBox();
		txtVcOut.Location = new Point(12, 138);
		txtVcOut.Size = new Size(520, 23);
		txtVcOut.MaxLength = 24;
		fxGroup4.Controls.Add(txtVcOut);
		btnVcApply = new FxButton();
		btnVcApply.Text = "应用改名";
		btnVcApply.Location = new Point(12, 176);
		btnVcApply.Size = new Size(120, 30);
		btnVcApply.Primary = true;
		btnVcApply.Click += (object param0, EventArgs param1) =>
		{
			ApplyVcRenameClick(resetDefault: false);
		};
		fxGroup4.Controls.Add(btnVcApply);
		btnVcReset = new FxButton();
		btnVcReset.Text = "恢复默认名";
		btnVcReset.Location = new Point(142, 176);
		btnVcReset.Size = new Size(120, 30);
		btnVcReset.Click += (object param0, EventArgs param1) =>
		{
			ApplyVcRenameClick(resetDefault: true);
		};
		fxGroup4.Controls.Add(btnVcReset);
		lblVcStatus = new Label();
		lblVcStatus.Location = new Point(12, 214);
		lblVcStatus.Size = new Size(672, 20);
		lblVcStatus.Tag = "sub";
		lblVcStatus.AutoEllipsis = true;
		lblVcStatus.BackColor = Color.Transparent;
		lblVcStatus.Text = "";
		fxGroup4.Controls.Add(lblVcStatus);
		FxGroup fxGroup5 = new FxGroup();
		fxGroup5.Text = "说明";
		fxGroup5.Location = new Point(0, 268);
		fxGroup5.Size = new Size(748, 164);
		pageVc.Controls.Add(fxGroup5);
		Label label20 = new Label();
		label20.Text = "• 名字建议不超过 16 个字：太长时部分老程序（MME 通道）会把后缀截掉。\r\n• 改名需要管理员权限：点「应用改名」后 Windows 会弹出一次确认框，点「是」即可。\r\n• 改名前请先停止变声；改名后引擎会自动重启一次以刷新设备列表（约十几秒）。\r\n• 新名字后面带“ (VB-Audio Virtual Cable)”；个别软件缓存了旧名，重启该软件即可。\r\n• 随时可以点「恢复默认名」还原为 CABLE Output / CABLE Input。";
		label20.Location = new Point(12, 28);
		label20.Size = new Size(672, 120);
		label20.Tag = "sub";
		label20.BackColor = Color.Transparent;
		fxGroup5.Controls.Add(label20);
		FxGroup fxGroup6 = new FxGroup();
		fxGroup6.Text = "① 目标音色 / 模型装载器";
		fxGroup6.Location = new Point(0, 0);
		fxGroup6.Size = new Size(748, 138);
		pageCal.Controls.Add(fxGroup6);
		Label label21 = new Label();
		label21.Text = "目标音色：";
		label21.Location = new Point(12, 28);
		label21.Size = new Size(72, 20);
		label21.Tag = "sub";
		label21.BackColor = Color.Transparent;
		fxGroup6.Controls.Add(label21);
		txtCalibTarget = new TextBox();
		txtCalibTarget.Location = new Point(86, 26);
		txtCalibTarget.Size = new Size(420, 23);
		txtCalibTarget.ReadOnly = true;
		txtCalibTarget.Text = calibTargetPath;
		fxGroup6.Controls.Add(txtCalibTarget);
		btnBrowseTarget = new FxButton();
		btnBrowseTarget.Text = "选择…";
		btnBrowseTarget.Location = new Point(514, 24);
		btnBrowseTarget.Size = new Size(88, 26);
		btnBrowseTarget.Click += BrowseCalibTarget;
		fxGroup6.Controls.Add(btnBrowseTarget);
		Label label22 = new Label();
		label22.Text = "模型装载器：";
		label22.Location = new Point(12, 60);
		label22.Size = new Size(80, 20);
		label22.Tag = "sub";
		label22.BackColor = Color.Transparent;
		fxGroup6.Controls.Add(label22);
		txtLoader = new TextBox();
		txtLoader.Location = new Point(96, 58);
		txtLoader.Size = new Size(300, 23);
		txtLoader.ReadOnly = true;
		txtLoader.Text = loaderDir;
		fxGroup6.Controls.Add(txtLoader);
		btnDetectLoader = new FxButton();
		btnDetectLoader.Text = "探测 ASR";
		btnDetectLoader.Location = new Point(404, 56);
		btnDetectLoader.Size = new Size(88, 26);
		btnDetectLoader.Click += DetectLoader;
		fxGroup6.Controls.Add(btnDetectLoader);
		cboSlot = new FxCombo();
		cboSlot.Location = new Point(500, 56);
		cboSlot.Size = new Size(234, 28);
		cboSlot.SelectedIndexChanged += OnSlotChanged;
		fxGroup6.Controls.Add(cboSlot);
		lblLoaderResult = new Label();
		lblLoaderResult.Location = new Point(12, 92);
		lblLoaderResult.Size = new Size(716, 30);
		lblLoaderResult.Tag = "sub";
		lblLoaderResult.BackColor = Color.Transparent;
		lblLoaderResult.AutoEllipsis = true;
		lblLoaderResult.Text = ((loaderDir.Length > 0) ? "同目录模型装载器已找到；点「探测 ASR」或「生成中文稿」自动发现 ASR 槽位。" : "未找到同级的「模型装载器」文件夹；请确认软件与模型装载器在同一版本目录下。");
		fxGroup6.Controls.Add(lblLoaderResult);
		FxGroup fxGroup7 = new FxGroup();
		fxGroup7.Text = "② 中文朗读稿（目标语音转写，可直接修改）";
		fxGroup7.Location = new Point(0, 146);
		fxGroup7.Size = new Size(748, 122);
		pageCal.Controls.Add(fxGroup7);
		txtScript = new TextBox();
		txtScript.Location = new Point(12, 28);
		txtScript.Size = new Size(440, 62);
		txtScript.Multiline = true;
		txtScript.ScrollBars = ScrollBars.Vertical;
		txtScript.WordWrap = true;
		txtScript.Font = UiFonts.Normal;
		fxGroup7.Controls.Add(txtScript);
		Label label23 = new Label();
		label23.Text = "取前";
		label23.Location = new Point(486, 32);
		label23.Size = new Size(36, 20);
		label23.Tag = "sub";
		label23.BackColor = Color.Transparent;
		fxGroup7.Controls.Add(label23);
		nudClipSec = new NumericUpDown();
		nudClipSec.Location = new Point(524, 26);
		nudClipSec.Size = new Size(52, 23);
		nudClipSec.Minimum = 4m;
		nudClipSec.Maximum = 20m;
		nudClipSec.DecimalPlaces = 0;
		nudClipSec.Value = 10m;
		nudClipSec.ValueChanged += (object param0, EventArgs param1) =>
		{
			if (!calibSync)
			{
				calibSync = true;
				if (nudCalibSec != null)
				{
					nudCalibSec.Value = nudClipSec.Value;
				}
				calibSync = false;
				lblScriptStatus.Text = "目标片段已改为前 " + (int)nudClipSec.Value + " 秒；请重新点「生成中文稿」，录音秒数已同步。";
			}
		};
		fxGroup7.Controls.Add(nudClipSec);
		Label label24 = new Label();
		label24.Text = "秒";
		label24.Location = new Point(580, 32);
		label24.Size = new Size(22, 20);
		label24.Tag = "sub";
		label24.BackColor = Color.Transparent;
		fxGroup7.Controls.Add(label24);
		btnTranscribe = new FxButton();
		btnTranscribe.Text = "生成中文稿";
		btnTranscribe.Location = new Point(626, 26);
		btnTranscribe.Size = new Size(110, 28);
		btnTranscribe.Click += (object param0, EventArgs param1) =>
		{
			TranscribeTarget();
		};
		fxGroup7.Controls.Add(btnTranscribe);
		lblScriptStatus = new Label();
		lblScriptStatus.Location = new Point(12, 96);
		lblScriptStatus.Size = new Size(716, 20);
		lblScriptStatus.Tag = "sub";
		lblScriptStatus.BackColor = Color.Transparent;
		lblScriptStatus.AutoEllipsis = true;
		lblScriptStatus.Text = "目标说中文时，ASR 结果即朗读稿；默认只取目标前 10 秒（可改 4–20），朗读时长自动同步。";
		fxGroup7.Controls.Add(lblScriptStatus);
		FxGroup fxGroup8 = new FxGroup();
		fxGroup8.Text = "③ 我照稿朗读（录音）";
		fxGroup8.Location = new Point(0, 276);
		fxGroup8.Size = new Size(748, 80);
		pageCal.Controls.Add(fxGroup8);
		lblCalibMic = new Label();
		lblCalibMic.Location = new Point(12, 26);
		lblCalibMic.Size = new Size(424, 20);
		lblCalibMic.Tag = "sub";
		lblCalibMic.BackColor = Color.Transparent;
		lblCalibMic.AutoEllipsis = true;
		lblCalibMic.Text = "录音麦克风：沿用主通道所选麦克风";
		fxGroup8.Controls.Add(lblCalibMic);
		Label label25 = new Label();
		label25.Text = "录音秒数：";
		label25.Location = new Point(444, 26);
		label25.Size = new Size(72, 20);
		label25.Tag = "sub";
		label25.BackColor = Color.Transparent;
		fxGroup8.Controls.Add(label25);
		nudCalibSec = new NumericUpDown();
		nudCalibSec.Location = new Point(516, 23);
		nudCalibSec.Size = new Size(56, 23);
		nudCalibSec.Minimum = 4m;
		nudCalibSec.Maximum = 20m;
		nudCalibSec.DecimalPlaces = 0;
		nudCalibSec.Value = 10m;
		fxGroup8.Controls.Add(nudCalibSec);
		btnRecord = new FxButton();
		btnRecord.Text = "● 开始录音";
		btnRecord.Location = new Point(588, 21);
		btnRecord.Size = new Size(148, 28);
		btnRecord.Click += (object param0, EventArgs param1) =>
		{
			RecordCalib();
		};
		fxGroup8.Controls.Add(btnRecord);
		lblRecordStatus = new Label();
		lblRecordStatus.Location = new Point(12, 52);
		lblRecordStatus.Size = new Size(716, 20);
		lblRecordStatus.Tag = "sub";
		lblRecordStatus.BackColor = Color.Transparent;
		lblRecordStatus.AutoEllipsis = true;
		lblRecordStatus.Text = "录音前会自动停止正在运行的变声；请按②的中文稿自然朗读，不要刻意压低或抬高音调。";
		fxGroup8.Controls.Add(lblRecordStatus);
		FxGroup fxGroup9 = new FxGroup();
		fxGroup9.Text = "④ 对比差值并启用（实时 DSP 会套用这组差值）";
		fxGroup9.Location = new Point(0, 362);
		fxGroup9.Size = new Size(748, 112);
		pageCal.Controls.Add(fxGroup9);
		btnRunCalib = new FxButton();
		btnRunCalib.Text = "对比并启用差值";
		btnRunCalib.Location = new Point(12, 22);
		btnRunCalib.Size = new Size(166, 30);
		btnRunCalib.Primary = true;
		btnRunCalib.Click += (object param0, EventArgs param1) =>
		{
			RunCalib();
		};
		fxGroup9.Controls.Add(btnRunCalib);
		btnClearCalib = new FxButton();
		btnClearCalib.Text = "关闭校准（直通）";
		btnClearCalib.Location = new Point(188, 22);
		btnClearCalib.Size = new Size(148, 30);
		btnClearCalib.Click += (object param0, EventArgs param1) =>
		{
			ClearCalib();
		};
		fxGroup9.Controls.Add(btnClearCalib);
		lblDelta = new Label();
		lblDelta.Location = new Point(12, 56);
		lblDelta.Size = new Size(716, 24);
		lblDelta.Tag = "sub";
		lblDelta.BackColor = Color.Transparent;
		lblDelta.AutoEllipsis = true;
		lblDelta.Text = "尚未生成差值。";
		fxGroup9.Controls.Add(lblDelta);
		lblCalibState = new Label();
		lblCalibState.Location = new Point(12, 84);
		lblCalibState.Size = new Size(716, 24);
		lblCalibState.Tag = "sub";
		lblCalibState.BackColor = Color.Transparent;
		lblCalibState.AutoEllipsis = true;
		lblCalibState.Text = "当前校准：未启用";
		fxGroup9.Controls.Add(lblCalibState);
		SwitchPage(0);
	}

	private void OpenExternal(string url)
	{
		try
		{
			if (!string.IsNullOrEmpty(url) && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo(url);
				processStartInfo.UseShellExecute = true;
				Process.Start(processStartInfo);
			}
		}
		catch
		{
		}
	}

	private string CleanAdUrl(string u)
	{
		u = (u ?? "").Trim();
		if (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return u;
		}
		return "";
	}

	private Image DownloadAdImage(string url)
	{
		try
		{
			url = (url ?? "").Trim();
			if (url.StartsWith("/"))
			{
				url = "https://jiemoai.work" + url;
			}
			if (url.Length == 0 || (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
			{
				return null;
			}
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
			httpWebRequest.Timeout = 4000;
			httpWebRequest.ReadWriteTimeout = 4000;
			httpWebRequest.UserAgent = "MicBeauty/4.0";
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using Stream stream = httpWebResponse.GetResponseStream();
			if (stream == null)
			{
				return null;
			}
			using MemoryStream memoryStream = new MemoryStream();
			byte[] array = new byte[8192];
			int count;
			while ((count = stream.Read(array, 0, array.Length)) > 0)
			{
				memoryStream.Write(array, 0, count);
			}
			memoryStream.Position = 0L;
			using Image original = Image.FromStream(memoryStream);
			return new Bitmap(original);
		}
		catch
		{
			return null;
		}
	}

	private void BuildAdBand()
	{
		pnlAd = new Panel();
		pnlAd.Location = new Point(16, 576);
		pnlAd.Size = new Size(724, 80);
		pnlAd.BackColor = Color.FromArgb(245, 247, 250);
		pnlAd.BorderStyle = BorderStyle.FixedSingle;
		pnlAd.Tag = "ad";
		pnlAd.Visible = false;
		pnlAdA = new Panel();
		pnlAdA.BackColor = Color.White;
		pnlAdA.BorderStyle = BorderStyle.FixedSingle;
		pnlAdA.Tag = "ad";
		pnlAdA.Cursor = Cursors.Hand;
		pnlAdA.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(CurrentAdTarget());
		};
		picAdA = new PictureBox();
		picAdA.Dock = DockStyle.Fill;
		picAdA.SizeMode = PictureBoxSizeMode.Zoom;
		picAdA.BackColor = Color.White;
		picAdA.Visible = false;
		picAdA.Cursor = Cursors.Hand;
		picAdA.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(CurrentAdTarget());
		};
		lblAdA = new Label();
		lblAdA.Dock = DockStyle.Fill;
		lblAdA.TextAlign = ContentAlignment.MiddleCenter;
		lblAdA.AutoEllipsis = true;
		lblAdA.BackColor = Color.Transparent;
		lblAdA.ForeColor = Color.FromArgb(31, 35, 45);
		lblAdA.Font = UiFonts.Normal;
		lblAdA.Visible = false;
		lblAdA.Cursor = Cursors.Hand;
		lblAdA.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(CurrentAdTarget());
		};
		btnAd = new Button();
		btnAd.FlatStyle = FlatStyle.Flat;
		btnAd.FlatAppearance.BorderSize = 0;
		btnAd.BackColor = Color.FromArgb(107, 138, 26);
		btnAd.ForeColor = Color.FromArgb(16, 26, 6);
		btnAd.Font = new Font("Microsoft YaHei", 9.75f, FontStyle.Bold);
		btnAd.Text = adButtonText;
		btnAd.Size = new Size(86, 30);
		btnAd.Visible = false;
		btnAd.TabStop = true;
		btnAd.Cursor = Cursors.Hand;
		btnAd.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(CurrentAdTarget());
		};
		btnAd.MouseEnter += (object param0, EventArgs param1) =>
		{
			btnAd.BackColor = Color.FromArgb(85, 112, 15);
			PauseAdCarousel();
		};
		btnAd.MouseLeave += (object param0, EventArgs param1) =>
		{
			btnAd.BackColor = Color.FromArgb(107, 138, 26);
			OnAdPointerLeave();
		};
		btnAd.MouseDown += (object param0, MouseEventArgs param1) =>
		{
			btnAd.BackColor = Color.FromArgb(76, 100, 12);
		};
		btnAd.MouseUp += (object param0, MouseEventArgs param1) =>
		{
			bool flag = btnAd.ClientRectangle.Contains(btnAd.PointToClient(Cursor.Position));
			btnAd.BackColor = (flag ? Color.FromArgb(85, 112, 15) : Color.FromArgb(107, 138, 26));
		};
		btnAd.Enter += (object param0, EventArgs param1) =>
		{
			PauseAdCarousel();
		};
		btnAd.Leave += (object param0, EventArgs param1) =>
		{
			OnAdPointerLeave();
		};
		btnAd.Paint += (object s, PaintEventArgs pe) =>
		{
			if (btnAd.Focused)
			{
				using (GraphicsPath path = RoundPath(new Rectangle(1, 1, btnAd.Width - 3, btnAd.Height - 3), 14))
				{
					using Pen pen = new Pen(Color.FromArgb(201, 242, 90), 2f);
					pe.Graphics.DrawPath(pen, path);
				}
			}
		};
		pnlAdA.Controls.Add(picAdA);
		pnlAdA.Controls.Add(lblAdA);
		pnlAdA.Controls.Add(btnAd);
		btnAd.BringToFront();
		lblAdA.BringToFront();
		btnAdCloseA = CreateAdCloseButton();
		btnAdCloseA.Name = "btnAdCloseA";
		btnAdCloseA.Click += (object param0, EventArgs param1) =>
		{
			CloseAdBandByUser();
		};
		pnlAdA.Controls.Add(btnAdCloseA);
		btnAdCloseA.BringToFront();
		picAdA.Paint += (object s, PaintEventArgs pe) =>
		{
			DrawAdDots(pe.Graphics);
		};
		pnlAdA.MouseEnter += (object param0, EventArgs param1) =>
		{
			PauseAdCarousel();
		};
		pnlAdA.MouseLeave += (object param0, EventArgs param1) =>
		{
			OnAdPointerLeave();
		};
		picAdA.MouseEnter += (object param0, EventArgs param1) =>
		{
			PauseAdCarousel();
		};
		picAdA.MouseLeave += (object param0, EventArgs param1) =>
		{
			OnAdPointerLeave();
		};
		lblAdA.MouseEnter += (object param0, EventArgs param1) =>
		{
			PauseAdCarousel();
		};
		lblAdA.MouseLeave += (object param0, EventArgs param1) =>
		{
			OnAdPointerLeave();
		};
		pnlAdB = new Panel();
		pnlAdB.BackColor = Color.White;
		pnlAdB.BorderStyle = BorderStyle.FixedSingle;
		pnlAdB.Tag = "ad";
		pnlAdB.Cursor = Cursors.Hand;
		pnlAdB.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(adUrlB);
		};
		picAdB = new PictureBox();
		picAdB.Dock = DockStyle.Fill;
		picAdB.SizeMode = PictureBoxSizeMode.Zoom;
		picAdB.BackColor = Color.White;
		picAdB.Visible = false;
		picAdB.Cursor = Cursors.Hand;
		picAdB.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(adUrlB);
		};
		lblAdB = new Label();
		lblAdB.Dock = DockStyle.Fill;
		lblAdB.TextAlign = ContentAlignment.MiddleCenter;
		lblAdB.AutoEllipsis = true;
		lblAdB.BackColor = Color.Transparent;
		lblAdB.ForeColor = Color.FromArgb(31, 35, 45);
		lblAdB.Font = UiFonts.Normal;
		lblAdB.Visible = false;
		lblAdB.Cursor = Cursors.Hand;
		lblAdB.Click += (object param0, EventArgs param1) =>
		{
			OpenAdUrl(adUrlB);
		};
		pnlAdB.Controls.Add(picAdB);
		pnlAdB.Controls.Add(lblAdB);
		btnAdCloseB = CreateAdCloseButton();
		btnAdCloseB.Name = "btnAdCloseB";
		btnAdCloseB.Click += (object param0, EventArgs param1) =>
		{
			CloseAdBandByUser();
		};
		pnlAdB.Controls.Add(btnAdCloseB);
		btnAdCloseB.BringToFront();
		pnlAd.Controls.Add(pnlAdA);
		pnlAd.Controls.Add(pnlAdB);
		canvas.Controls.Add(pnlAd);
		LayoutAdBand();
	}

	private Button CreateAdCloseButton()
	{
		Button button = new Button();
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 2;
		button.FlatAppearance.BorderColor = Color.FromArgb(185, 28, 28);
		button.BackColor = Color.FromArgb(220, 38, 38);
		button.ForeColor = Color.White;
		button.Font = new Font("Microsoft YaHei", 13f, FontStyle.Bold);
		button.Text = "×";
		button.TextAlign = ContentAlignment.MiddleCenter;
		button.Size = new Size(32, 32);
		button.Cursor = Cursors.Hand;
		button.TabStop = true;
		button.AccessibleName = "关闭广告";
		try
		{
			button.Region = new Region(RoundPath(new Rectangle(0, 0, 32, 32), 16));
		}
		catch
		{
		}
		button.MouseEnter += (object param0, EventArgs param1) =>
		{
			button.BackColor = Color.FromArgb(185, 28, 28);
			PauseAdCarousel();
		};
		button.MouseLeave += (object param0, EventArgs param1) =>
		{
			button.BackColor = Color.FromArgb(220, 38, 38);
			OnAdPointerLeave();
		};
		return button;
	}

	private void LayoutAdBand()
	{
		if (pnlAd == null || pnlAdA == null || pnlAdB == null)
		{
			return;
		}
		int num = 8;
		int num2 = 8;
		int num3 = pnlAd.ClientSize.Width - num * 2;
		int num4 = pnlAd.ClientSize.Height - num * 2;
		if (num3 >= 20 && num4 >= 10)
		{
			if (pnlAdB.Visible)
			{
				int num5 = (num3 - num2) / 2;
				pnlAdA.SetBounds(num, num, num5, num4);
				pnlAdB.SetBounds(num + num5 + num2, num, num5, num4);
			}
			else
			{
				pnlAdA.SetBounds(num, num, num3, num4);
			}
			if (btnAd != null)
			{
				btnAd.Location = new Point(pnlAdA.ClientSize.Width - btnAd.Width - 48, pnlAdA.ClientSize.Height - btnAd.Height - 8);
			}
			if (btnAdCloseA != null)
			{
				btnAdCloseA.Location = new Point(pnlAdA.ClientSize.Width - btnAdCloseA.Width - 6, 6);
				btnAdCloseA.BringToFront();
			}
			if (btnAdCloseB != null)
			{
				btnAdCloseB.Location = new Point(pnlAdB.ClientSize.Width - btnAdCloseB.Width - 6, 6);
				btnAdCloseB.BringToFront();
			}
		}
	}

	private GraphicsPath RoundPath(Rectangle r, int radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		if (r.Width <= 0 || r.Height <= 0)
		{
			return graphicsPath;
		}
		int num = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
		if (num <= 1)
		{
			graphicsPath.AddRectangle(r);
			return graphicsPath;
		}
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	private void UpdateAdButton()
	{
		if (btnAd == null)
		{
			return;
		}
		string text = (string.IsNullOrEmpty(adButtonText) ? "查看详情" : adButtonText);
		btnAd.Text = text;
		Size size = TextRenderer.MeasureText(text, btnAd.Font, new Size(1000, 100), TextFormatFlags.NoPadding);
		btnAd.Size = new Size(Math.Min(180, Math.Max(76, size.Width + 28)), 30);
		try
		{
			Region region = btnAd.Region;
			btnAd.Region = new Region(RoundPath(btnAd.ClientRectangle, 15));
			region?.Dispose();
		}
		catch
		{
		}
	}

	private void DrawAdDots(Graphics g)
	{
		if (adSlides == null || adSlides.Count <= 1 || picAdA == null)
		{
			return;
		}
		int count = adSlides.Count;
		int num = 6;
		int num2 = 6;
		int num3 = count * num + (count - 1) * num2;
		int num4 = (picAdA.Width - num3) / 2;
		int num5 = picAdA.Height - num - 4;
		if (num4 < 4 || num5 < 0)
		{
			return;
		}
		for (int i = 0; i < count; i++)
		{
			Color color = ((i == adSlideIndex) ? Color.FromArgb(107, 138, 26) : Color.FromArgb(56, 16, 26, 6));
			using SolidBrush brush = new SolidBrush(color);
			g.FillEllipse(brush, num4 + i * (num + num2), num5, num, num);
		}
	}

	private void PauseAdCarousel()
	{
		try
		{
			if (adCarouselTimer != null)
			{
				adCarouselTimer.Stop();
			}
		}
		catch
		{
		}
	}

	private void ResumeAdCarousel()
	{
		if (adClosedThisRun)
		{
			return;
		}
		try
		{
			if (adCarouselTimer != null && pnlAd != null && pnlAd.Visible && adSlides != null && adSlides.Count > 1)
			{
				bool flag = btnAd != null && btnAd.Focused;
				bool flag2 = pnlAdA != null && pnlAdA.Visible && pnlAdA.ClientRectangle.Contains(pnlAdA.PointToClient(Cursor.Position));
				if (!flag && !flag2)
				{
					adCarouselTimer.Start();
				}
			}
		}
		catch
		{
		}
	}

	private void OnAdPointerLeave()
	{
		try
		{
			if (pnlAdA == null || !pnlAdA.Visible || !pnlAdA.ClientRectangle.Contains(pnlAdA.PointToClient(Cursor.Position)))
			{
				ResumeAdCarousel();
			}
		}
		catch
		{
		}
	}

	private void OpenAdUrl(string url)
	{
		if (!string.IsNullOrEmpty(url) && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
		{
			OpenExternal(url);
		}
	}

	private string CurrentAdTarget()
	{
		if (adSlides != null && adSlides.Count > 0)
		{
			AdSlotData adSlotData = adSlides[adSlideIndex % adSlides.Count];
			if (adSlotData != null)
			{
				return CleanAdUrl(adSlotData.Url);
			}
		}
		return adUrlA;
	}

	private void StopAdCarousel()
	{
		try
		{
			if (adCarouselTimer != null)
			{
				adCarouselTimer.Stop();
				adCarouselTimer.Dispose();
			}
		}
		catch
		{
		}
		adCarouselTimer = null;
	}

	private void CloseAdBandByUser()
	{
		adClosedThisRun = true;
		try
		{
			if (adTimer != null)
			{
				adTimer.Stop();
			}
		}
		catch
		{
		}
		HideAdBand();
	}

	private void HideAdBand()
	{
		StopAdCarousel();
		adSlides = new List<AdSlotData>();
		if (pnlAd != null)
		{
			pnlAd.Visible = false;
		}
		if (btnAd != null)
		{
			btnAd.Visible = false;
		}
		adUrlA = "";
		adUrlB = "";
	}

	private void ShowAdSlide(int idx)
	{
		if (adClosedThisRun)
		{
			return;
		}
		if (adSlides == null || adSlides.Count == 0)
		{
			return;
		}
		int count = adSlides.Count;
		adSlideIndex = (idx % count + count) % count;
		AdSlotData adSlotData = adSlides[adSlideIndex];
		if (adSlotData != null)
		{
			picAdA.Image = adSlotData.Image;
			picAdA.Visible = true;
			lblAdA.Visible = false;
			if (btnAd != null)
			{
				UpdateAdButton();
				btnAd.Visible = true;
				btnAd.BringToFront();
			}
			if (btnAdCloseA != null)
			{
				btnAdCloseA.Visible = true;
				btnAdCloseA.BringToFront();
			}
			try
			{
				picAdA.Invalidate();
			}
			catch
			{
			}
			pnlAdA.Visible = true;
			pnlAd.Visible = true;
		}
	}

	private void ApplyImageAd(bool enabled, int intervalMs, string buttonText, List<AdSlotData> slides)
	{
		if (adClosedThisRun)
		{
			HideAdBand();
			return;
		}
		StopAdCarousel();
		adSlides = new List<AdSlotData>();
		adSlideIndex = 0;
		if (!enabled || slides == null || slides.Count == 0)
		{
			HideAdBand();
			return;
		}
		adSlides = slides;
		adButtonText = (string.IsNullOrEmpty(buttonText) ? "查看详情" : buttonText);
		adUrlA = "";
		adUrlB = "";
		pnlAdB.Visible = false;
		pnlAd.Visible = true;
		LayoutAdBand();
		ShowAdSlide(0);
		if (slides.Count > 1)
		{
			int num = intervalMs;
			if (num < 1000)
			{
				num = 8000;
			}
			adCarouselTimer = new System.Windows.Forms.Timer();
			adCarouselTimer.Interval = num;
			adCarouselTimer.Tick += (object param0, EventArgs param1) =>
			{
				ShowAdSlide(adSlideIndex + 1);
			};
			adCarouselTimer.Start();
		}
	}

	private void SetAdSlot(Panel p, PictureBox pic, Label lbl, AdSlotData d, out string target)
	{
		target = "";
		try
		{
			pic.Image = null;
		}
		catch
		{
		}
		if (d == null)
		{
			p.Visible = false;
			return;
		}
		target = CleanAdUrl(d.Url);
		if (d.Image != null)
		{
			pic.Image = d.Image;
			pic.Visible = true;
			lbl.Visible = false;
		}
		else
		{
			pic.Visible = false;
			lbl.Text = d.Text ?? "";
			lbl.Visible = true;
		}
		Cursor cursor = (pic.Cursor = (p.Cursor = (string.IsNullOrEmpty(target) ? Cursors.Default : Cursors.Hand)));
		lbl.Cursor = cursor;
		p.Visible = true;
	}

	private void ApplyAdBand(bool enabled, string mode, List<AdSlotData> slots)
	{
		if (adClosedThisRun)
		{
			HideAdBand();
			return;
		}
		StopAdCarousel();
		adSlides = new List<AdSlotData>();
		if (btnAd != null)
		{
			btnAd.Visible = false;
		}
		if (!enabled || slots == null || slots.Count == 0)
		{
			HideAdBand();
			return;
		}
		AdSlotData adSlotData = slots[0];
		AdSlotData adSlotData2 = ((slots.Count > 1) ? slots[1] : null);
		if (mode != "two")
		{
			adSlotData2 = null;
		}
		bool flag = adSlotData != null && (adSlotData.Image != null || !string.IsNullOrEmpty(adSlotData.Text));
		bool flag2 = adSlotData2 != null && (adSlotData2.Image != null || !string.IsNullOrEmpty(adSlotData2.Text));
		if (!flag && flag2)
		{
			adSlotData = adSlotData2;
			adSlotData2 = null;
			flag = true;
			flag2 = false;
		}
		if (!flag)
		{
			HideAdBand();
			return;
		}
		SetAdSlot(pnlAdA, picAdA, lblAdA, adSlotData, out adUrlA);
		if (flag2)
		{
			SetAdSlot(pnlAdB, picAdB, lblAdB, adSlotData2, out adUrlB);
		}
		else
		{
			pnlAdB.Visible = false;
			adUrlB = "";
		}
		pnlAd.Visible = true;
		LayoutAdBand();
	}

	private void StartAdLoad()
	{
		if (adClosedThisRun)
		{
			return;
		}
		try
		{
			Thread thread = new Thread(() =>
			{
				try
				{
					try
					{
						ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
					}
					catch
					{
					}
					string text = Environment.GetEnvironmentVariable("MICBEAUTY_VOICE_AD_URL");
					if (string.IsNullOrEmpty(text))
					{
						text = "https://jiemoai.work/api/voice-ad";
					}
					string text2 = Http.Get(text, 3000);
					if (!string.IsNullOrEmpty(text2))
					{
						JsonObj jsonObj = new JsonObj(text2);
						bool ven = jsonObj.Bool("enabled");
						string btn = jsonObj.Str("buttonText");
						int intervalMs = 8000;
						try
						{
							intervalMs = (int)jsonObj.Float("intervalMs");
						}
						catch
						{
						}
						if (intervalMs <= 0)
						{
							try
							{
								intervalMs = (int)(jsonObj.Float("intervalSeconds") * 1000f);
							}
							catch
							{
							}
						}
						if (intervalMs < 1000)
						{
							intervalMs = 8000;
						}
						List<JsonObj> list = jsonObj.List("slides");
						List<AdSlotData> slides = new List<AdSlotData>();
						if (ven && list != null)
						{
							for (int i = 0; i < list.Count; i++)
							{
								JsonObj jsonObj2 = list[i];
								string text3 = jsonObj2.Str("image");
								if (!string.IsNullOrEmpty(text3))
								{
									Image image = DownloadAdImage(text3);
									if (image != null)
									{
										AdSlotData item = new AdSlotData
										{
											Image = image,
											Url = jsonObj2.Str("url"),
											Text = jsonObj2.Str("title")
										};
										slides.Add(item);
									}
								}
							}
						}
						if (IsHandleCreated && !IsDisposed)
						{
							BeginInvoke((Action)(() =>
							{
								if (ven && slides.Count > 0)
								{
									ApplyImageAd(enabled: true, intervalMs, btn, slides);
								}
								else
								{
									ApplyImageAd(enabled: false, intervalMs, btn, slides);
								}
							}));
						}
					}
					else
					{
						string text4 = Http.Get("https://jiemoai.work/api/loader-ad", 3000);
						if (!string.IsNullOrEmpty(text4))
						{
							JsonObj jsonObj3 = new JsonObj(text4);
							bool enabled = jsonObj3.Bool("enabled");
							string mode = jsonObj3.Str("mode");
							if (string.IsNullOrEmpty(mode))
							{
								mode = "one";
							}
							List<JsonObj> list2 = jsonObj3.List("slots");
							List<AdSlotData> list3 = new List<AdSlotData>();
							if (list2 != null && list2.Count > 0)
							{
								for (int num = 0; num < list2.Count && num < 2; num++)
								{
									JsonObj jsonObj4 = list2[num];
									AdSlotData adSlotData = new AdSlotData
									{
										Text = (jsonObj4.Str("text") ?? ""),
										Url = jsonObj4.Str("url")
									};
									if (string.IsNullOrEmpty(adSlotData.Url))
									{
										adSlotData.Url = jsonObj4.Str("link");
									}
									string text5 = jsonObj4.Str("image");
									if (string.IsNullOrEmpty(text5))
									{
										text5 = jsonObj4.Str("imageUrl");
									}
									if (!string.IsNullOrEmpty(text5))
									{
										adSlotData.Image = DownloadAdImage(text5);
									}
									if (adSlotData.Image != null || !string.IsNullOrEmpty(adSlotData.Text))
									{
										list3.Add(adSlotData);
									}
								}
							}
							else
							{
								AdSlotData adSlotData2 = new AdSlotData
								{
									Text = (jsonObj3.Str("text") ?? ""),
									Url = jsonObj3.Str("url")
								};
								if (!string.IsNullOrEmpty(adSlotData2.Text))
								{
									list3.Add(adSlotData2);
								}
							}
							if (IsHandleCreated && !IsDisposed)
							{
								BeginInvoke((Action)(() =>
								{
									ApplyAdBand(enabled, mode, list3);
								}));
							}
						}
					}
				}
				catch
				{
				}
			});
			thread.IsBackground = true;
			thread.Start();
		}
		catch
		{
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

	private static void ApplyDarkTitleBar(IntPtr hwnd, bool dark)
	{
		try
		{
			int attrValue = (dark ? 1 : 0);
			if (DwmSetWindowAttribute(hwnd, 20, ref attrValue, 4) != 0)
			{
				DwmSetWindowAttribute(hwnd, 19, ref attrValue, 4);
			}
		}
		catch
		{
		}
	}

	private bool ShowDisclaimer(bool requireAgree)
	{
		bool accepted = false;
		string text = string.Join("\r\n", "麦克风美声 v4.0 · 使用须知与免责声明", "更新日期：2026-12-25\u3000开发者：芥末（个人开发者）", "", "一、软件说明", "本软件是一款本地实时变声工具：用你提供的参考音频，通过本机模型改变麦克风音色。软件不提供模型下载/托管服务，模型由用户通过模型装载器或官方来源自行配置；本软件不内置、不推荐、不提供任何用于规避内容安全、身份核验或平台风控的模型或功能。", "本软件版权归作者所有；购买、授权、分发或广告合作请联系作者。未经作者授权，不得转售、反编译、批量分发或去除版权/授权标识。", "", "二、合法使用与声音授权（请务必阅读）", "1. 你只能使用本人的声音，或已经取得目标声音权利人明确、可证明授权的音色作为参考音频。", "2. 严禁将本软件用于：冒充他人、诈骗、虚假宣传、伪造证据、恶意骚扰、诽谤、色情或未成年人相关违法内容、绕过实名/身份验证/风控、侵犯他人声音权、肖像权、名誉权、隐私权、著作权或其他合法权益。", "3. 使用他人声音（包括但不限于公众人物、演员、主播、配音员）进行制作、发布、传播或商业使用前，必须自行取得合法授权，并遵守《中华人民共和国民法典》《网络安全法》《个人信息保护法》《互联网信息服务深度合成管理规定》等法律法规及平台规则。", "4. 使用本软件产生的一切内容与后果由你自行承担；如发现违法/侵权用途，作者有权拒绝提供服务并配合有关部门处理。", "", "三、数据与隐私", "参考音频、目标音色、提取结果、模型与配置默认仅保存在本机，不上传作者服务器；本软件不主动收集个人身份信息。实时变声只在本机耳返和虚拟声卡间流转。", "启动或刷新时，本软件会向官方网站请求广告位配置（只上行请求，不携带参考音频、录音或本机文件）；点击广告会跳转外部浏览器。使用第三方模型、插件或平台时，请自行确认其隐私政策与许可条款。", "", "四、广告位与第三方组件", "页脚广告位内容由官方网站控制台下发或由第三方提供，点击后跳转外部页面；广告内容与作者无关，请自行甄别。", "本软件使用/依赖的第三方组件包括但不限于：ONNX Runtime（MIT）、MeanVC2（Apache-2.0）、UVR MDX-Net 模型及 Kim_Vocal_2（遵循上游作者许可）、CAM++ 3D-Speaker（Apache-2.0）、VB-Audio Virtual Cable（第三方驱动，需自行安装并遵守其许可）。完整说明见「第三方与许可.txt」及模型目录中的 LICENSE/NOTICE 文件。", "", "五、免责声明", "本软件按“现状”提供，作者不对变声效果、音色相似度、稳定性、准确性、合法性、适用性或不侵权作任何明示或默示担保；因使用或无法使用本软件造成的任何直接或间接损失，作者不承担责任。", "你通过本软件输出的全部内容由你自行判断并承担责任；未成年人应在监护人陪同下使用。", "", "六、作者与联系方式", "开发者：芥末（个人开发者）", "QQ：1057787214", "邮箱：1057787214@qq.com", "哔哩哔哩：454168353", "官方网站：jiemoai.work（更新、公告、授权与条款以官网发布为准）", "", "七、其他", "继续使用本软件即视为你已完整阅读并同意上述全部条款。如不同意，请停止使用并关闭本软件。本说明适用中华人民共和国法律。");
		Form dlg = new Form();
		try
		{
			dlg.Text = "使用须知与免责声明 · 麦克风美声 v4.0";
			dlg.ClientSize = new Size(700, 590);
			dlg.StartPosition = FormStartPosition.CenterScreen;
			dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
			dlg.MaximizeBox = false;
			dlg.MinimizeBox = false;
			dlg.ShowInTaskbar = true;
			dlg.TopMost = true;
			ThemeDef dt = Themes.Cur;
			dlg.BackColor = dt.BgBottom;
			dlg.ForeColor = dt.Text;
			dlg.Font = new Font("Microsoft YaHei", 9f);
			dlg.HandleCreated += (object param0, EventArgs param1) =>
			{
				ApplyDarkTitleBar(dlg.Handle, dt.Dark);
			};
			dlg.Shown += (object param0, EventArgs param1) =>
			{
				ApplyDarkTitleBar(dlg.Handle, dt.Dark);
			};
			Label label = new Label();
			label.Text = "使用须知与免责声明";
			label.Font = new Font("Microsoft YaHei", 12f, FontStyle.Bold);
			label.ForeColor = dt.TitleText;
			label.Location = new Point(20, 12);
			label.Size = new Size(660, 28);
			dlg.Controls.Add(label);
			Label label2 = new Label();
			label2.Text = (requireAgree ? "请完整阅读下列条款。勾选「我已阅读并同意」后点「同意」才能继续使用；点「不同意」或直接关闭窗口，程序会退出。" : "作者、官网、广告位与合法性提示；如需继续使用请关闭本窗口。");
			label2.ForeColor = dt.SubText;
			label2.Location = new Point(20, 42);
			label2.Size = new Size(660, 20);
			dlg.Controls.Add(label2);
			TextBox textBox = new TextBox();
			textBox.Multiline = true;
			textBox.ReadOnly = true;
			textBox.ScrollBars = ScrollBars.Vertical;
			textBox.BorderStyle = BorderStyle.FixedSingle;
			textBox.BackColor = dt.InputBack;
			textBox.ForeColor = dt.InputText;
			textBox.Font = new Font("Microsoft YaHei", 9f);
			textBox.Location = new Point(20, 68);
			textBox.Size = new Size(660, 420);
			textBox.Text = text;
			dlg.Controls.Add(textBox);
			CheckBox chk = null;
			if (requireAgree)
			{
				chk = new CheckBox();
				chk.Text = "我已阅读并同意上述全部条款";
				chk.ForeColor = dt.Text;
				chk.BackColor = Color.Transparent;
				chk.Location = new Point(20, 500);
				chk.Size = new Size(360, 24);
				dlg.Controls.Add(chk);
			}
			Button ok = new Button();
			ok.Text = (requireAgree ? "同意" : "关闭");
			ok.Location = new Point(474, 538);
			ok.Size = new Size(100, 32);
			ok.BackColor = dt.PrimaryFrom;
			ok.ForeColor = dt.PrimaryText;
			ok.FlatStyle = FlatStyle.Flat;
			ok.FlatAppearance.BorderSize = 0;
			ok.Enabled = !requireAgree;
			dlg.Controls.Add(ok);
			Button button = new Button();
			button.Text = "不同意";
			button.Location = new Point(584, 538);
			button.Size = new Size(96, 32);
			button.BackColor = dt.BtnBack;
			button.ForeColor = dt.BtnText;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderSize = 0;
			button.Visible = requireAgree;
			dlg.Controls.Add(button);
			if (requireAgree)
			{
				chk.CheckedChanged += (object param0, EventArgs param1) =>
				{
					ok.Enabled = chk.Checked;
				};
				ok.Click += (object param0, EventArgs param1) =>
				{
					accepted = true;
					dlg.DialogResult = DialogResult.OK;
					dlg.Close();
				};
				button.Click += (object param0, EventArgs param1) =>
				{
					accepted = false;
					dlg.DialogResult = DialogResult.Cancel;
					dlg.Close();
				};
				dlg.AcceptButton = ok;
				dlg.CancelButton = button;
			}
			else
			{
				ok.Click += (object param0, EventArgs param1) =>
				{
					accepted = true;
					dlg.DialogResult = DialogResult.OK;
					dlg.Close();
				};
				dlg.AcceptButton = ok;
				dlg.CancelButton = ok;
			}
			textBox.TabStop = false;
			textBox.Select(0, 0);
			if (requireAgree && chk != null)
			{
				dlg.ActiveControl = chk;
			}
			else
			{
				dlg.ActiveControl = ok;
			}
			dlg.ShowDialog(this);
		}
		finally
		{
			if (dlg != null)
			{
				((IDisposable)dlg).Dispose();
			}
		}
		return accepted;
	}

	private static bool LooksLikeModelDir(string dir)
	{
		try
		{
			return !string.IsNullOrEmpty(dir) && Directory.Exists(dir) && File.Exists(Path.Combine(dir, "content_160ms.onnx")) && File.Exists(Path.Combine(dir, "speaker.onnx"));
		}
		catch
		{
			return false;
		}
	}

	private static bool LooksLikeLoaderDir(string dir)
	{
		try
		{
			if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
			{
				return false;
			}
			if (File.Exists(Path.Combine(dir, "模型装载器.ps1")) || File.Exists(Path.Combine(dir, "模型装载器.exe")))
			{
				return true;
			}
			return Directory.Exists(Path.Combine(dir, "引擎", "vc", "models")) || Directory.Exists(Path.Combine(dir, "引擎", "asr"));
		}
		catch
		{
			return false;
		}
	}

	private static string DeriveLoaderFromModel(string mdir)
	{
		try
		{
			string text = Path.GetFullPath(mdir);
			for (int i = 0; i < 8; i++)
			{
				if (LooksLikeLoaderDir(text))
				{
					return text;
				}
				DirectoryInfo directoryInfo = Directory.GetParent(text);
				if (directoryInfo != null)
				{
					text = directoryInfo.FullName;
					continue;
				}
				break;
			}
		}
		catch
		{
		}
		return "";
	}

	private string FindModelDirUnder(string root)
	{
		if (string.IsNullOrEmpty(root))
		{
			return "";
		}
		try
		{
			if (LooksLikeModelDir(root))
			{
				return root;
			}
			string[] array = new string[6]
			{
				Path.Combine("引擎", "vc", "models", "meanvc2-onnx", "int8"),
				Path.Combine("引擎", "vc", "models", "meanvc2-onnx"),
				Path.Combine("vc", "models", "meanvc2-onnx", "int8"),
				Path.Combine("models", "meanvc2-onnx", "int8"),
				"int8",
				"meanvc2-onnx"
			};
			string[] array2 = array;
			foreach (string path in array2)
			{
				string text = Path.Combine(root, path);
				if (LooksLikeModelDir(text))
				{
					return text;
				}
			}
			string[] directories = Directory.GetDirectories(root);
			foreach (string text2 in directories)
			{
				string text3 = Path.GetFileName(text2).ToLowerInvariant();
				if (text3.StartsWith("meanvc2"))
				{
					if (LooksLikeModelDir(text2))
					{
						return text2;
					}
					string text4 = Path.Combine(text2, "int8");
					if (LooksLikeModelDir(text4))
					{
						return text4;
					}
				}
				switch (text3)
				{
				case "vc":
				case "models":
				case "引擎":
				{
					string[] directories2 = Directory.GetDirectories(text2);
					foreach (string text5 in directories2)
					{
						string text6 = Path.GetFileName(text5).ToLowerInvariant();
						if (text6.StartsWith("meanvc2"))
						{
							if (LooksLikeModelDir(text5))
							{
								return text5;
							}
							string text7 = Path.Combine(text5, "int8");
							if (LooksLikeModelDir(text7))
							{
								return text7;
							}
						}
					}
					break;
				}
				}
			}
		}
		catch
		{
		}
		return "";
	}

	private string FindUvrDirUnder(string root)
	{
		if (string.IsNullOrEmpty(root))
		{
			return "";
		}
		try
		{
			string[] array = new string[4]
			{
				Path.Combine("引擎", "vc", "models", "uvr"),
				Path.Combine("vc", "models", "uvr"),
				Path.Combine("models", "uvr"),
				"uvr"
			};
			string[] array2 = array;
			foreach (string path in array2)
			{
				string text = Path.Combine(root, path);
				if (File.Exists(Path.Combine(text, "Kim_Vocal_2.onnx")))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return "";
	}

	private string LoaderFromRegistry()
	{
		try
		{
			string[] array = new string[4] { "Software\\JIEMOAI\\模型装载器", "Software\\JIEMOAI\\DIY-AI模型装载器", "Software\\JiemoAI\\Loader", "Software\\jiemoai\\loader" };
			string[] array2 = array;
			foreach (string name in array2)
			{
				using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(name))
				{
					if (registryKey != null)
					{
						string[] array3 = new string[4] { "InstallPath", "Path", "路径", "" };
						foreach (string name2 in array3)
						{
							string text = registryKey.GetValue(name2) as string;
							if (!string.IsNullOrEmpty(text) && (LooksLikeLoaderDir(text) || FindModelDirUnder(text).Length > 0))
							{
								return text;
							}
						}
					}
				}
				using RegistryKey registryKey2 = Registry.LocalMachine.OpenSubKey(name);
				if (registryKey2 == null)
				{
					continue;
				}
				string[] array4 = new string[4] { "InstallPath", "Path", "路径", "" };
				foreach (string name3 in array4)
				{
					string text2 = registryKey2.GetValue(name3) as string;
					if (!string.IsNullOrEmpty(text2) && (LooksLikeLoaderDir(text2) || FindModelDirUnder(text2).Length > 0))
					{
						return text2;
					}
				}
			}
			string[] array5 = new string[2] { "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall", "Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall" };
			string[] array6 = array5;
			foreach (string name4 in array6)
			{
				using RegistryKey registryKey3 = Registry.CurrentUser.OpenSubKey(name4);
				if (registryKey3 == null)
				{
					continue;
				}
				string[] subKeyNames = registryKey3.GetSubKeyNames();
				foreach (string name5 in subKeyNames)
				{
					using RegistryKey registryKey4 = registryKey3.OpenSubKey(name5);
					if (registryKey4 == null)
					{
						continue;
					}
					string text3 = (registryKey4.GetValue("DisplayName") as string) ?? "";
					if (text3.IndexOf("模型装载器", StringComparison.OrdinalIgnoreCase) >= 0 || text3.IndexOf("DIY-AI", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						string text4 = (registryKey4.GetValue("InstallLocation") as string) ?? "";
						if (!string.IsNullOrEmpty(text4) && (LooksLikeLoaderDir(text4) || FindModelDirUnder(text4).Length > 0))
						{
							return text4;
						}
					}
				}
			}
		}
		catch
		{
		}
		return "";
	}

	private string SearchLoaderOnDisk()
	{
		try
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			List<string> list = new List<string>();
			try
			{
				DriveInfo[] drives = DriveInfo.GetDrives();
				foreach (DriveInfo driveInfo in drives)
				{
					if (driveInfo.DriveType == DriveType.Fixed && driveInfo.IsReady)
					{
						list.Add(driveInfo.RootDirectory.FullName);
					}
				}
			}
			catch
			{
			}
			string text = "";
			try
			{
				text = Directory.GetParent(AppDir).FullName;
			}
			catch
			{
			}
			list.Add(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
			list.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
			list.Add(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
			list.Add(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
			if (text.Length > 0)
			{
				list.Add(text);
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in list)
			{
				if (string.IsNullOrEmpty(item) || !Directory.Exists(item) || !hashSet.Add(item))
				{
					continue;
				}
				Queue<string> queue = new Queue<string>();
				queue.Enqueue(item);
				int num = 0;
				while (queue.Count > 0 && num <= 3 && stopwatch.ElapsedMilliseconds < 2500)
				{
					int count = queue.Count;
					for (int j = 0; j < count; j++)
					{
						string path = queue.Dequeue();
						try
						{
							string[] directories = Directory.GetDirectories(path);
							foreach (string text2 in directories)
							{
								if (stopwatch.ElapsedMilliseconds <= 2500)
								{
									string fileName = Path.GetFileName(text2);
									if (fileName.IndexOf("模型装载器", StringComparison.OrdinalIgnoreCase) >= 0 && (LooksLikeLoaderDir(text2) || FindModelDirUnder(text2).Length > 0))
									{
										return text2;
									}
									if (fileName.IndexOf("meanvc2", StringComparison.OrdinalIgnoreCase) >= 0 && FindModelDirUnder(text2).Length > 0)
									{
										return text2;
									}
									if (num < 3)
									{
										queue.Enqueue(text2);
									}
									continue;
								}
								break;
							}
						}
						catch
						{
						}
					}
					num++;
				}
			}
		}
		catch
		{
		}
		return "";
	}

	private string ResolveLoaderDir()
	{
		if (resolvedLoaderDir != null)
		{
			return resolvedLoaderDir;
		}
		resolvedLoaderDir = "";
		try
		{
			string text = CfgGet("meanvc2_model_dir", "");
			if (LooksLikeModelDir(text))
			{
				resolvedModelDir = text;
				resolvedLoaderDir = DeriveLoaderFromModel(text);
				resolvedUvrDir = FindUvrDirUnder(resolvedLoaderDir);
				if (resolvedLoaderDir.Length > 0)
				{
					return resolvedLoaderDir;
				}
			}
			string dir = CfgGet("loader_dir", "");
			if (LooksLikeLoaderDir(dir))
			{
				resolvedLoaderDir = dir;
				return resolvedLoaderDir;
			}
			List<string> list = new List<string>();
			list.Add(ResolveSiblingLoaderDir());
			try
			{
				list.Add(Path.Combine(Directory.GetParent(AppDir).FullName, "模型装载器"));
			}
			catch
			{
			}
			try
			{
				list.Add(Path.Combine(Directory.GetParent(Directory.GetParent(AppDir).FullName).FullName, "模型装载器"));
			}
			catch
			{
			}
			list.Add(Path.Combine(AppDir, "模型装载器"));
			foreach (string item in list)
			{
				if (LooksLikeLoaderDir(item) || FindModelDirUnder(item).Length > 0)
				{
					resolvedLoaderDir = item;
					return resolvedLoaderDir;
				}
			}
			string text2 = LoaderFromRegistry();
			if (text2.Length > 0)
			{
				resolvedLoaderDir = text2;
				return resolvedLoaderDir;
			}
			string text3 = SearchLoaderOnDisk();
			if (text3.Length > 0)
			{
				string text4 = DeriveLoaderFromModel(FindModelDirUnder(text3));
				resolvedLoaderDir = ((text4.Length > 0) ? text4 : text3);
				return resolvedLoaderDir;
			}
		}
		catch
		{
		}
		return resolvedLoaderDir;
	}

	private string ResolveMeanVC2Dir()
	{
		if (resolvedModelDir != null)
		{
			return resolvedModelDir;
		}
		resolvedModelDir = "";
		try
		{
			string dir = CfgGet("meanvc2_model_dir", "");
			if (LooksLikeModelDir(dir))
			{
				resolvedModelDir = dir;
				return resolvedModelDir;
			}
			string text = ResolveLoaderDir();
			string[] array = new string[3]
			{
				Path.Combine(text, "引擎", "vc", "models", "meanvc2-onnx", "int8"),
				Path.Combine(text, "引擎", "vc", "models", "meanvc2-onnx"),
				Path.Combine(text, "引擎", "vc", "models", "meanvc2")
			};
			string[] array2 = array;
			foreach (string dir2 in array2)
			{
				if (LooksLikeModelDir(dir2))
				{
					resolvedModelDir = dir2;
					return resolvedModelDir;
				}
			}
			if (text.Length > 0)
			{
				string text2 = FindModelDirUnder(text);
				if (text2.Length > 0)
				{
					resolvedModelDir = text2;
					return resolvedModelDir;
				}
			}
		}
		catch
		{
		}
		return resolvedModelDir;
	}

	private string ResolveUvrDir()
	{
		if (resolvedUvrDir != null)
		{
			return resolvedUvrDir;
		}
		resolvedUvrDir = "";
		try
		{
			string text = CfgGet("uvr_model_dir", "");
			if (text.Length > 0 && File.Exists(Path.Combine(text, "Kim_Vocal_2.onnx")))
			{
				resolvedUvrDir = text;
				return resolvedUvrDir;
			}
			string root = ResolveLoaderDir();
			string text2 = FindUvrDirUnder(root);
			if (text2.Length > 0)
			{
				resolvedUvrDir = text2;
				return resolvedUvrDir;
			}
			string text3 = ResolveMeanVC2Dir();
			if (text3.Length > 0)
			{
				try
				{
					string fullName = Directory.GetParent(Directory.GetParent(text3).FullName).FullName;
					string path = Path.Combine(fullName, "uvr");
					if (File.Exists(Path.Combine(path, "Kim_Vocal_2.onnx")))
					{
						resolvedUvrDir = path;
						return resolvedUvrDir;
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return resolvedUvrDir;
	}

	private bool UvrModelReady()
	{
		return ResolveUvrDir().Length > 0;
	}

	private void ResetModelPathCache()
	{
		resolvedLoaderDir = null;
		resolvedModelDir = null;
		resolvedUvrDir = null;
	}

	private void OnEnvHintClick()
	{
		try
		{
			string text = ResolveMeanVC2Dir();
			if (text.Length > 0)
			{
				string text2 = ResolveLoaderDir();
				string text3 = "当前模型：\\n" + text + "\\n\\n模型装载器：\\n" + ((text2.Length > 0) ? text2 : "（未识别到装载器根目录，不影响使用）") + "\\n\\n要更换模型位置吗？点「确定」选择新的「模型装载器」文件夹；点「取消」保持不变。";
				if (MessageBox.Show(this, text3, "模型位置", MessageBoxButtons.OKCancel) != DialogResult.OK)
				{
					return;
				}
			}
			LocateModelLoader(showErrors: true);
		}
		catch
		{
		}
	}

	private bool LocateModelLoader(bool showErrors)
	{
		if (ResolveMeanVC2Dir().Length > 0)
		{
			return true;
		}
		if (showErrors)
		{
			DialogResult dialogResult = MessageBox.Show(this, "没有自动找到 MeanVC2 模型。\\n\\n请点「确定」选择「模型装载器」文件夹（通常文件夹名就是“模型装载器”），\\n也可以直接选它里面的 引擎\\\\vc\\\\models\\\\meanvc2-onnx 文件夹。\\n选择一次后软件会记住，下次不用再选。", "选择模型位置", MessageBoxButtons.OKCancel);
			if (dialogResult != DialogResult.OK)
			{
				return false;
			}
		}
		string text = "";
		try
		{
			text = Directory.GetParent(AppDir).FullName;
		}
		catch
		{
		}
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "选择模型装载器文件夹（或 meanvc2-onnx 文件夹）";
		folderBrowserDialog.ShowNewFolderButton = false;
		if (text.Length > 0)
		{
			folderBrowserDialog.SelectedPath = text;
		}
		if (folderBrowserDialog.ShowDialog(this) != DialogResult.OK)
		{
			return false;
		}
		string selectedPath = folderBrowserDialog.SelectedPath;
		string text2 = FindModelDirUnder(selectedPath);
		if (text2.Length == 0)
		{
			MessageBox.Show(this, "这个文件夹里没有找到 MeanVC2 模型（需要 content_160ms.onnx 和 speaker.onnx）。\\n请选择「模型装载器」文件夹，或它里面的 引擎\\\\vc\\\\models\\\\meanvc2-onnx\\\\int8 文件夹。", "模型位置");
			return false;
		}
		string text3 = DeriveLoaderFromModel(text2);
		if (text3.Length == 0)
		{
			text3 = selectedPath;
		}
		string text4 = FindUvrDirUnder(text3);
		if (text4.Length == 0)
		{
			text4 = FindUvrDirUnder(selectedPath);
		}
		resolvedModelDir = text2;
		resolvedLoaderDir = text3;
		resolvedUvrDir = text4;
		loaderDir = text3;
		try
		{
			cfg["meanvc2_model_dir"] = text2;
			cfg["loader_dir"] = text3;
			if (text4.Length > 0)
			{
				cfg["uvr_model_dir"] = text4;
			}
		}
		catch
		{
		}
		SaveConfig();
		RefreshEnvHint();
		if (showErrors)
		{
			MessageBox.Show(this, "已记住模型位置：\\n" + text2 + ((text4.Length > 0) ? "\\n净化模型：已找到" : "\\n净化模型：未找到（提取仍可用，但不会去 BGM）"), "模型位置");
		}
		return true;
	}

	private bool IsCleanVoicePath(string path)
	{
		if (path == null)
		{
			return false;
		}
		if (path.EndsWith("_clean.wav", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (path.EndsWith("_raw.wav", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		try
		{
			return File.Exists(Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_raw.wav"));
		}
		catch
		{
			return false;
		}
	}

	private void RefreshEnvHint()
	{
		if (lblEnvHint == null)
		{
			return;
		}
		try
		{
			string text = ResolveMeanVC2Dir();
			string text2 = ((txtRef == null) ? "" : txtRef.Text.Trim());
			string text3 = "音色：未选择";
			if (text2.Length > 0 && File.Exists(text2))
			{
				text3 = "音色：" + FriendlyVoiceName(text2) + (IsCleanVoicePath(text2) ? "（净化版）" : "（原始版，未净化）");
			}
			string text4 = ((text.Length > 0) ? "模型：MeanVC2 已就绪" : "⚠ 未找到 MeanVC2 模型：点此选择模型装载器");
			string text5 = (UvrModelReady() ? "净化：UVR 可用" : "净化：UVR 缺失（提取不会去 BGM）");
			string text6 = text4 + " · " + text3 + " · " + text5;
			if (lblEnvHint.Text != text6)
			{
				lblEnvHint.Text = text6;
			}
			lblEnvHint.Cursor = ((text.Length > 0) ? Cursors.Default : Cursors.Hand);
		}
		catch
		{
		}
	}

	private void LaunchExtractor()
	{
		string text = Path.Combine(AppDir, "音色提取");
		string text2 = Path.Combine(text, "音色提取器.exe");
		if (!File.Exists(text2))
		{
			MessageBox.Show(this, "找不到音色提取器：" + text2 + "\n请确认软件目录完整（音色提取 子文件夹）。", "麦克风美声");
			return;
		}
		try
		{
			if (exProc != null && !exProc.HasExited)
			{
				ShowExtractorWindow(exProc.MainWindowHandle);
				lblStatus.Text = "音色提取器已在运行";
				return;
			}
		}
		catch
		{
		}
		string text3 = ResolveUvrDir();
		if (text3.Length == 0)
		{
			MessageBox.Show(this, "提醒：没有找到去背景音乐模型 Kim_Vocal_2（模型装载器\\引擎\\vc\\models\\uvr）。\n现在仍可提取目标音色，但不会自动去 BGM 净化；要净化请让模型装载器补上 uvr 模型。", "麦克风美声");
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = text2;
			processStartInfo.WorkingDirectory = text;
			processStartInfo.UseShellExecute = false;
			if (text3.Length > 0)
			{
				processStartInfo.EnvironmentVariables["UVR_MODEL_DIR"] = text3;
			}
			string text4 = ResolveLoaderDir();
			if (text4.Length > 0)
			{
				processStartInfo.EnvironmentVariables["LOADER_DIR"] = text4;
			}
			try
			{
				processStartInfo.EnvironmentVariables["MICBEAUTY_THEME"] = Themes.Cur.Name;
			}
			catch
			{
			}
			exProc = Process.Start(processStartInfo);
			lblStatus.Text = "音色提取器已打开：提取完成后回到本软件，在「① 目标音色」里选它";
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "启动音色提取器失败：" + ex.Message, "麦克风美声");
		}
	}

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	private static void ShowExtractorWindow(IntPtr hWnd)
	{
		try
		{
			if (!(hWnd == IntPtr.Zero))
			{
				ShowWindow(hWnd, 9);
				SetForegroundWindow(hWnd);
			}
		}
		catch
		{
		}
	}

	private void CheckRefHandoff()
	{
		try
		{
			string path = Path.Combine(AppDir, "数据", "参考音色_待用.txt");
			if (!File.Exists(path))
			{
				return;
			}
			string text = "";
			try
			{
				text = File.ReadAllText(path, Encoding.UTF8).Trim();
			}
			catch
			{
			}
			try
			{
				File.Delete(path);
			}
			catch
			{
			}
			if (text.Length == 0 || !File.Exists(text))
			{
				lblStatus.Text = "音色提取器传来的参考音色不存在";
				return;
			}
			bool flag = mainRunning;
			txtRef.Text = text;
			if (chkUsePeerVoice != null && chkUsePeerVoice.Checked)
			{
				chkUsePeerVoice.Checked = false;
			}
			cfg["ref_path"] = text;
			SaveConfig();
			string fileName = Path.GetFileName(text);
			if (flag)
			{
				try
				{
					Http.Post("http://127.0.0.1:1240/stop", "{}", 2000);
				}
				catch
				{
				}
				if (StartVcInternal(showErrors: false))
				{
					lblStatus.Text = "已切换参考音色：" + fileName;
				}
				else
				{
					lblStatus.Text = "已载入参考音色（重新启动后生效）：" + fileName;
				}
			}
			else
			{
				lblStatus.Text = "已载入参考音色：" + fileName;
			}
		}
		catch
		{
		}
	}

	private void SwitchPage(int idx)
	{
		activePage = idx;
		if (pageMain != null)
		{
			pageMain.Visible = idx == 0;
		}
		if (pagePeer != null)
		{
			pagePeer.Visible = false;
		}
		if (pageVc != null)
		{
			pageVc.Visible = idx == 2;
		}
		if (pageCal != null)
		{
			pageCal.Visible = false;
		}
		if (idx == 2 && !vcRenaming)
		{
			RefreshVcNames();
		}
		if (navBtns != null)
		{
			for (int i = 0; i < navBtns.Length; i++)
			{
				navBtns[i].Primary = navPages != null && i < navPages.Length && navPages[i] == idx;
				navBtns[i].Invalidate();
			}
		}
	}

	private static void ReadCurrentVcNames(out string mic, out string outp)
	{
		mic = "";
		outp = "";
		try
		{
			foreach (VcRename.Endpoint item in VcRename.FindCable())
			{
				if (item.Kind == "Capture" && mic.Length == 0)
				{
					mic = item.Desc;
				}
				else if (item.Kind == "Render" && outp.Length == 0)
				{
					outp = item.Desc;
				}
			}
		}
		catch
		{
		}
	}

	private void RefreshVcNames()
	{
		ReadCurrentVcNames(out var mic, out var outp);
		if (txtVcMic != null)
		{
			txtVcMic.Text = ((mic.Length > 0) ? mic : CfgGet("vc_mic_name", "CABLE Output"));
		}
		if (txtVcOut != null)
		{
			txtVcOut.Text = ((outp.Length > 0) ? outp : CfgGet("vc_out_name", "CABLE Input"));
		}
		if (lblVcStatus != null)
		{
			if (mic.Length == 0 && outp.Length == 0)
			{
				lblVcStatus.Text = "未检测到 VB-Audio Virtual Cable 虚拟声卡";
				return;
			}
			lblVcStatus.Text = "当前：虚拟麦克风「" + mic + "」，播放端「" + outp + "」";
		}
	}

	private static string SanitizeVcName(string s)
	{
		if (s == null)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in s)
		{
			if (c >= ' ' && c != '"' && c != '\\' && c != '\u007f')
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString().Trim();
	}

	private static string QuoteArg(string s)
	{
		return "\"" + (s ?? "") + "\"";
	}

	private void ApplyVcRenameClick(bool resetDefault)
	{
		if (vcRenaming)
		{
			return;
		}
		if (mainRunning || peerRunning)
		{
			lblVcStatus.Text = "请先停止变声，再改虚拟声卡名称";
			return;
		}
		string mic = (resetDefault ? "CABLE Output" : (txtVcMic.Text ?? ""));
		string outp = (resetDefault ? "CABLE Input" : (txtVcOut.Text ?? ""));
		mic = SanitizeVcName(mic);
		outp = SanitizeVcName(outp);
		if (mic.Length == 0 || outp.Length == 0)
		{
			lblVcStatus.Text = "名称不能为空";
			return;
		}
		if (mic.Length > 24 || outp.Length > 24)
		{
			lblVcStatus.Text = "名称最长 " + 24 + " 个字";
			return;
		}
		txtVcMic.Text = mic;
		txtVcOut.Text = outp;
		vcRenaming = true;
		btnVcApply.Enabled = false;
		btnVcReset.Enabled = false;
		lblVcStatus.Text = "正在改虚拟声卡名称…";
		Thread thread = new Thread(() =>
		{
			DoVcRename(mic, outp);
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void DoVcRename(string mic, string outp)
	{
		bool ok = false;
		string status = "";
		try
		{
			if (VcRename.IsElevated())
			{
				VcRename.RenameResult renameResult = VcRename.Apply(mic, outp);
				ok = renameResult.Ok;
				status = renameResult.Message;
			}
			else
			{
				status = RunElevatedRename(mic, outp, out ok);
			}
		}
		catch (Exception ex)
		{
			ok = false;
			status = "改名异常：" + ex.Message;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				OnVcRenameDone(ok, status, mic, outp);
			}));
		}
		catch
		{
		}
	}

	private string RunElevatedRename(string mic, string outp, out bool ok)
	{
		ok = false;
		string path = Path.Combine(AppDir, "数据", "虚拟声卡改名结果.txt");
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		ProcessStartInfo processStartInfo = new ProcessStartInfo();
		processStartInfo.FileName = Application.ExecutablePath;
		processStartInfo.Arguments = "--vc-rename " + QuoteArg(mic) + " " + QuoteArg(outp);
		processStartInfo.UseShellExecute = true;
		processStartInfo.Verb = "runas";
		processStartInfo.WindowStyle = ProcessWindowStyle.Hidden;
		try
		{
			Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				return "无法启动管理员进程";
			}
			if (!process.WaitForExit(60000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
				return "等待管理员授权超时，未完成改名";
			}
			string text = "";
			try
			{
				if (File.Exists(path))
				{
					text = File.ReadAllText(path, Encoding.UTF8);
				}
			}
			catch
			{
			}
			ReadCurrentVcNames(out var mic2, out var outp2);
			ok = string.Equals(mic2, mic, StringComparison.Ordinal) && string.Equals(outp2, outp, StringComparison.Ordinal);
			if (ok)
			{
				return "已改名为：虚拟麦克风「" + mic + "」，播放端「" + outp + "」";
			}
			if (text.StartsWith("ERR|"))
			{
				return "改名失败：" + text.Substring(4);
			}
			if (text.StartsWith("OK|"))
			{
				return "改名返回成功但核对不一致（当前：" + mic2 + " / " + outp2 + "）";
			}
			return "改名未完成（当前：" + mic2 + " / " + outp2 + "）";
		}
		catch (Win32Exception ex)
		{
			if (ex.NativeErrorCode == 1223 || ex.NativeErrorCode == 1625)
			{
				return "已取消（改名需要管理员权限）";
			}
			return "无法请求管理员权限：" + ex.Message;
		}
		catch (Exception ex2)
		{
			return "改名失败：" + ex2.Message;
		}
	}

	private void OnVcRenameDone(bool ok, string status, string mic, string outp)
	{
		vcRenaming = false;
		if (IsDisposed)
		{
			return;
		}
		btnVcApply.Enabled = true;
		btnVcReset.Enabled = true;
		if (!ok)
		{
			lblVcStatus.Text = status;
			return;
		}
		cfg["vc_mic_name"] = mic;
		cfg["vc_out_name"] = outp;
		SaveConfig();
		lblVcStatus.Text = "改名成功，正在重启引擎刷新设备…";
		Thread thread = new Thread(() =>
		{
			RestartEngineForRename();
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void RestartEngineForRename()
	{
		if (!EngineHealthy())
		{
			SetVcStatusFromBg("已改名（引擎未启动，启动引擎后设备列表生效）");
			return;
		}
		try
		{
			Http.Post("http://127.0.0.1:1240/shutdown", "{}", 1500);
		}
		catch
		{
		}
		for (int i = 0; i < 25; i++)
		{
			if (!EngineHealthy())
			{
				break;
			}
			Thread.Sleep(200);
		}
		if (EngineHealthy())
		{
			StopEngineByPort();
			for (int j = 0; j < 25; j++)
			{
				if (!EngineHealthy())
				{
					break;
				}
				Thread.Sleep(200);
			}
		}
		if (EngineHealthy())
		{
			SetVcStatusFromBg("改名成功，但引擎未退出；请手动重启引擎刷新设备名");
			return;
		}
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				engineStarting = false;
				StartEngine();
			}));
		}
		catch
		{
			return;
		}
		for (int num = 0; num < 400; num++)
		{
			if (EngineHealthy())
			{
				try
				{
					BeginInvoke((MethodInvoker)(() =>
					{
						AfterEngineBackForRename();
					}));
					return;
				}
				catch
				{
					return;
				}
			}
			Thread.Sleep(300);
		}
		SetVcStatusFromBg("引擎重启超时，请点「启动引擎」后点「刷新设备」");
	}

	private void AfterEngineBackForRename()
	{
		if (!IsDisposed)
		{
			LoadDevicesPreserving(preserve: true);
			if (lblVcStatus != null)
			{
				lblVcStatus.Text = "改名已生效，设备列表已刷新";
			}
		}
	}

	private void SetVcStatusFromBg(string text)
	{
		try
		{
			BeginInvoke((MethodInvoker)(() =>
			{
				if (lblVcStatus != null)
				{
					lblVcStatus.Text = text;
				}
			}));
		}
		catch
		{
		}
	}

	private static int FindPidListening(int port)
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo("netstat.exe", "-ano -p tcp");
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.RedirectStandardOutput = true;
			Process process = Process.Start(processStartInfo);
			string text = process.StandardOutput.ReadToEnd();
			process.WaitForExit(3000);
			string value = ":" + port;
			string[] array = text.Split('\n');
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				if (text3.StartsWith("TCP", StringComparison.OrdinalIgnoreCase))
				{
					string[] array2 = text3.Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
					if (array2.Length >= 5 && array2[1].EndsWith(value, StringComparison.Ordinal) && array2[3].Equals("LISTENING", StringComparison.OrdinalIgnoreCase) && int.TryParse(array2[4], out var result) && result > 0)
					{
						return result;
					}
				}
			}
		}
		catch
		{
		}
		return 0;
	}

	private static void StopEngineByPort()
	{
		int num = FindPidListening(1240);
		if (num <= 0)
		{
			return;
		}
		try
		{
			Process processById = Process.GetProcessById(num);
			if (processById.ProcessName.IndexOf("python", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				processById.Kill();
				processById.WaitForExit(2000);
			}
		}
		catch
		{
		}
	}

	private void OnThemeChanged(object sender, EventArgs e)
	{
		if (fillingTheme)
		{
			return;
		}
		Themes.Use(cboTheme.SelectedIndex);
		cfg["theme"] = Themes.Cur.Name;
		ApplyTheme();
		SaveConfig();
		try
		{
			if (exProc != null && !exProc.HasExited)
			{
				exProc.Kill();
				exProc = null;
				LaunchExtractor();
			}
		}
		catch
		{
		}
	}

	private void ApplyTheme()
	{
		ThemeDef cur = Themes.Cur;
		BackColor = cur.BgBottom;
		StyleTree(this, cur);
		if (canvas != null)
		{
			canvas.Redraw();
		}
	}

	private void StyleTree(Control parent, ThemeDef t)
	{
		if (parent.Tag as string == "ad")
		{
			return;
		}
		foreach (Control control3 in parent.Controls)
		{
			if (control3 is Label)
			{
				Label label = (Label)control3;
				label.AutoSize = false;
				label.Font = UiFonts.Normal;
				label.BackColor = Color.Transparent;
				string text = label.Tag as string;
				if (text == "title")
				{
					label.ForeColor = t.TitleText;
				}
				else if (text == "sub")
				{
					label.ForeColor = t.SubText;
				}
				else
				{
					label.ForeColor = t.Text;
				}
			}
			else if (control3 is TextBox)
			{
				control3.BackColor = t.InputBack;
				control3.ForeColor = t.InputText;
				((TextBox)control3).BorderStyle = (t.Dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D);
			}
			else if (control3 is ComboBox)
			{
				ComboBox comboBox = (ComboBox)control3;
				comboBox.BackColor = t.InputBack;
				comboBox.ForeColor = t.InputText;
				comboBox.FlatStyle = ((!t.Dark) ? FlatStyle.Standard : FlatStyle.Flat);
			}
			else if (control3 is NumericUpDown)
			{
				control3.BackColor = t.InputBack;
				control3.ForeColor = t.InputText;
				control3.Font = UiFonts.Normal;
				NumericUpDown numericUpDown = (NumericUpDown)control3;
				numericUpDown.BorderStyle = BorderStyle.FixedSingle;
				foreach (Control control4 in numericUpDown.Controls)
				{
					control4.BackColor = t.InputBack;
					control4.ForeColor = t.InputText;
					control4.Invalidate();
				}
			}
			if (control3.HasChildren && !(control3 is ComboBox) && !(control3 is NumericUpDown))
			{
				StyleTree(control3, t);
			}
			control3.Invalidate();
		}
	}

	private void BrowseRef(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Filter = "音频文件|*.wav;*.mp3|所有文件|*.*";
		openFileDialog.Title = "选择目标音色（3–10 秒干净人声 wav）";
		string text = Path.Combine(AppDir, "数据", "音色提取");
		if (Directory.Exists(text))
		{
			openFileDialog.InitialDirectory = text;
		}
		if (openFileDialog.ShowDialog(this) == DialogResult.OK)
		{
			ApplyVoicePath(openFileDialog.FileName, showErrors: true);
		}
	}

	private void DetectLoader(object sender, EventArgs e)
	{
		string dir = txtLoader.Text.Trim();
		if (dir.Length == 0)
		{
			dir = loaderDir;
		}
		if (dir.Length == 0)
		{
			dir = ResolveSiblingLoaderDir();
		}
		if (dir.Length == 0 || !Directory.Exists(dir))
		{
			lblLoaderResult.Text = "未找到模型装载器目录；请确认同级的「模型装载器」文件夹。";
			return;
		}
		loaderDir = dir;
		txtLoader.Text = dir;
		SaveConfig();
		lblLoaderResult.Text = "正在探测四个槽位…";
		btnDetectLoader.Enabled = false;
		Thread thread = new Thread(() =>
		{
			string text = Http.Post("http://127.0.0.1:1240/calibrate/detect", "{\"loader_dir\":\"" + Esc(dir) + "\"}", 9000);
			List<SlotItem> slots = new List<SlotItem>();
			string msg;
			if (text == null)
			{
				msg = "引擎未启动或无响应：请先点「启动引擎」，待引擎就绪后再探测（探测较慢时可稍等重试）。";
				calibDetected = false;
			}
			else
			{
				calibDetected = true;
				msg = ExtractJsonMessage(text);
				try
				{
					JsonObj jsonObj = new JsonObj(text);
					foreach (JsonObj item in jsonObj.List("candidates"))
					{
						SlotItem slotItem = new SlotItem
						{
							idx = (int)item.Float("idx"),
							usable = item.Bool("usable")
						};
						string text2 = item.Str("phase");
						bool flag = item.Bool("reachable");
						string text3 = item.Str("kind_label");
						string text4 = item.Str("model");
						string text5 = ((text2 == "run") ? "运行中" : "未运行");
						if (flag)
						{
							text5 += "·可达";
						}
						string text6 = (slotItem.usable ? "可对接" : "不可对接");
						string text7 = ((text4.Length > 0) ? (" · " + text4) : "");
						slotItem.Text = string.Format("{0} [{1}] {2}{3} —— {4}", item.Str("name"), text3, text5, text7, text6);
						slots.Add(slotItem);
					}
				}
				catch
				{
				}
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					FillSlotCombo(slots);
					if (slots.Count > 0)
					{
						SlotItem slotItem2 = cboSlot.SelectedItem as SlotItem;
						string text8 = null;
						if (slotItem2 != null && slotItem2.usable)
						{
							text8 = slotItem2.Text;
						}
						if (text8 == null)
						{
							foreach (SlotItem item2 in slots)
							{
								if (item2.usable)
								{
									text8 = item2.Text;
									break;
								}
							}
						}
						if (text8 != null)
						{
							lblLoaderResult.Text = "ASR 已自动选择：" + text8;
						}
						else
						{
							lblLoaderResult.Text = "未发现可对接的 ASR 槽位：请在模型装载器里启动「语音识别（ASR）」槽位，再点「探测 ASR」。";
						}
					}
					else
					{
						lblLoaderResult.Text = msg;
					}
					btnDetectLoader.Enabled = true;
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void FillSlotCombo(List<SlotItem> slots)
	{
		slotSelecting = true;
		cboSlot.Items.Clear();
		int num = -1;
		int num2 = -1;
		foreach (SlotItem slot in slots)
		{
			cboSlot.Items.Add(slot);
			int num3 = cboSlot.Items.Count - 1;
			if (slot.usable && num2 < 0)
			{
				num2 = num3;
			}
			if (slot.idx == selectedSlotIdx && slot.usable)
			{
				num = num3;
			}
		}
		int num4 = ((num >= 0) ? num : num2);
		if (num4 >= 0)
		{
			cboSlot.SelectedIndex = num4;
			selectedSlotIdx = (cboSlot.SelectedItem as SlotItem)?.idx ?? (-1);
		}
		else
		{
			cboSlot.ResetSelection();
			selectedSlotIdx = -1;
		}
		slotSelecting = false;
		SaveConfig();
	}

	private void OnSlotChanged(object sender, EventArgs e)
	{
		if (slotSelecting)
		{
			return;
		}
		if (!(cboSlot.SelectedItem is SlotItem slotItem))
		{
			selectedSlotIdx = -1;
		}
		else if (!slotItem.usable)
		{
			lblLoaderResult.Text = "该槽位不可对接转写，请选择语音识别（ASR）槽位。";
			slotSelecting = true;
			for (int i = 0; i < cboSlot.Items.Count; i++)
			{
				if (cboSlot.Items[i] is SlotItem slotItem2 && slotItem2.idx == selectedSlotIdx)
				{
					cboSlot.SelectedIndex = i;
					break;
				}
			}
			slotSelecting = false;
		}
		else
		{
			selectedSlotIdx = slotItem.idx;
			SaveConfig();
		}
	}

	private string ExtractJsonMessage(string json)
	{
		try
		{
			Regex regex = new Regex("\"message\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
			Match match = regex.Match(json);
			if (!match.Success)
			{
				return (json.Length > 300) ? json.Substring(0, 300) : json;
			}
			string value = match.Groups[1].Value;
			return value.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\\\"", "\"")
				.Replace("\\\\", "\\");
		}
		catch
		{
			return json;
		}
	}

	private static bool LooksLikeSpeaker(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		string text = name.ToUpperInvariant();
		if (!text.Contains("MONITOR") && !text.Contains("SPEAKER") && !name.Contains("扬声器"))
		{
			return name.Contains("显示器");
		}
		return true;
	}

	private string ResolveSiblingLoaderDir()
	{
		try
		{
			string fullPath = Path.GetFullPath(Path.Combine(AppDir, "..", "模型装载器"));
			if (Directory.Exists(fullPath))
			{
				return fullPath;
			}
		}
		catch
		{
		}
		return "";
	}

	private void BrowseCalibTarget(object sender, EventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Filter = "音频文件|*.wav;*.mp3;*.m4a;*.flac;*.ogg|所有文件|*.*";
		string text = Path.Combine(AppDir, "数据", "音色提取");
		if (Directory.Exists(text))
		{
			openFileDialog.InitialDirectory = text;
		}
		if (openFileDialog.ShowDialog(this) == DialogResult.OK)
		{
			calibTargetPath = openFileDialog.FileName;
			txtCalibTarget.Text = calibTargetPath;
			calibUserPath = "";
			txtScript.Text = "";
			lblScriptStatus.Text = "目标已选；正在读取时长，随后自动匹配朗读秒数…";
			lblRecordStatus.Text = "尚未录音。";
			lblDelta.Text = "尚未生成差值。";
			txtRef.Text = calibTargetPath;
			SaveConfig();
			RefreshCalibUi();
			ProbeTargetDuration(calibTargetPath);
		}
	}

	private void TranscribeTarget()
	{
		if (calibBusy)
		{
			return;
		}
		if (calibTargetPath.Length == 0 || !File.Exists(calibTargetPath))
		{
			lblScriptStatus.Text = "请先选择目标音色录音。";
			return;
		}
		if (!EngineHealthy())
		{
			lblScriptStatus.Text = "引擎未就绪，请先等右上角引擎就绪。";
			return;
		}
		string text = txtLoader.Text.Trim();
		if (text.Length == 0)
		{
			text = loaderDir;
		}
		if (text.Length == 0)
		{
			text = ResolveSiblingLoaderDir();
		}
		if (text.Length == 0 || !Directory.Exists(text))
		{
			lblScriptStatus.Text = "未找到模型装载器目录；请确认同级的「模型装载器」文件夹。";
			return;
		}
		loaderDir = text;
		txtLoader.Text = text;
		calibBusy = true;
		btnTranscribe.Enabled = false;
		lblScriptStatus.Text = "正在用模型装载器 ASR 转写目标语音…";
		int num = (int)nudClipSec.Value;
		string json = "{\"target_path\":\"" + Esc(calibTargetPath) + "\",\"loader_dir\":\"" + Esc(text) + "\",\"slot_idx\":" + selectedSlotIdx + ",\"clip_start\":0,\"clip_sec\":" + num + "}";
		lblScriptStatus.Text = "正在用模型装载器 ASR 转写目标前 " + num + " 秒…";
		Thread thread = new Thread(() =>
		{
			string resp = Http.Post("http://127.0.0.1:1240/calibrate/transcribe", json, 70000);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					OnTranscribeDone(resp);
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnTranscribeDone(string resp)
	{
		calibBusy = false;
		btnTranscribe.Enabled = true;
		if (resp == null)
		{
			lblScriptStatus.Text = "转写失败：引擎无响应。";
			return;
		}
		JsonObj jsonObj = new JsonObj(resp);
		if (!jsonObj.Bool("ok"))
		{
			lblScriptStatus.Text = "转写失败：" + jsonObj.Str("message");
			return;
		}
		string text = jsonObj.Str("text");
		string text2 = jsonObj.Str("error");
		if (text.Length == 0)
		{
			lblScriptStatus.Text = "转写没有返回文字" + ((text2.Length > 0) ? ("：" + text2) : "") + "；可手动输入/粘贴中文稿，或检查模型装载器 ASR 槽位是否已启动。";
			return;
		}
		txtScript.Text = text;
		lblScriptStatus.Text = "已生成 " + text.Length + " 字（目标前 " + (int)nudClipSec.Value + " 秒）；朗读时长已同步为 " + (int)nudCalibSec.Value + " 秒，请核对稿件后点 ③ 录音。";
	}

	private void StopAllForCalib()
	{
		try
		{
			Http.Post("http://127.0.0.1:1240/stop", "{}", 1500);
		}
		catch
		{
		}
		try
		{
			Http.Post("http://127.0.0.1:1240/peer/stop", "{}", 1500);
		}
		catch
		{
		}
		try
		{
			Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 1500);
		}
		catch
		{
		}
		mainRunning = false;
		peerRunning = false;
		monitorRunning = false;
		if (btnStart != null)
		{
			btnStart.Enabled = true;
		}
		if (btnStop != null)
		{
			btnStop.Enabled = false;
		}
		if (btnStopPeer != null)
		{
			btnStopPeer.Enabled = false;
		}
		if (lblStatus != null)
		{
			lblStatus.Text = "校准前已停止变声";
		}
	}

	private void RecordCalib()
	{
		if (calibBusy)
		{
			return;
		}
		string text = SelName(cboInput);
		if (text.Length == 0)
		{
			lblRecordStatus.Text = "没有选择麦克风：请先在「主通道」选好麦克风输入，再回来录音。";
			return;
		}
		if (!EngineHealthy())
		{
			lblRecordStatus.Text = "引擎未就绪，无法录音。";
			return;
		}
		StopAllForCalib();
		calibUserPath = "";
		calibBusy = true;
		btnRecord.Enabled = false;
		double secs = (double)nudCalibSec.Value;
		lblRecordStatus.Text = "正在录音（" + secs.ToString("0") + " 秒）：请照②的中文稿朗读…";
		string json = "{\"input\":\"" + Esc(text) + "\",\"seconds\":" + secs.ToString("0.0", CultureInfo.InvariantCulture) + "}";
		Thread thread = new Thread(() =>
		{
			string resp = Http.Post("http://127.0.0.1:1240/calibrate/record", json, (int)(secs * 1000.0) + 30000);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					OnRecordDone(resp);
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnRecordDone(string resp)
	{
		calibBusy = false;
		btnRecord.Enabled = true;
		if (resp == null)
		{
			lblRecordStatus.Text = "录音失败：引擎无响应。";
			return;
		}
		JsonObj jsonObj = new JsonObj(resp);
		if (!jsonObj.Bool("ok"))
		{
			lblRecordStatus.Text = "录音失败：" + jsonObj.Str("message");
			return;
		}
		string text = FixPath(jsonObj.Str("path"));
		if (text.Length == 0 || !File.Exists(text))
		{
			lblRecordStatus.Text = "录音失败：未生成文件。";
			return;
		}
		calibUserPath = text;
		lblRecordStatus.Text = "录音完成：" + Path.GetFileName(text) + "（峰值 " + jsonObj.NumText("peak") + " / RMS " + jsonObj.NumText("rms") + "）；可重录，或点④对比并启用差值。";
	}

	private void ProbeTargetDuration(string path)
	{
		if (!EngineHealthy())
		{
			calibSync = true;
			nudClipSec.Value = 10m;
			nudCalibSec.Value = 10m;
			calibSync = false;
			lblScriptStatus.Text = "引擎未就绪，先按默认取前 10 秒；就绪后请重新选择目标以自动匹配。";
			return;
		}
		string json = "{\"target_path\":\"" + Esc(path) + "\"}";
		Thread thread = new Thread(() =>
		{
			string resp = Http.Post("http://127.0.0.1:1240/calibrate/info", json, 25000);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					OnTargetInfo(path, resp);
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnTargetInfo(string path, string resp)
	{
		if (path != calibTargetPath)
		{
			return;
		}
		float num = 0f;
		if (resp != null)
		{
			JsonObj jsonObj = new JsonObj(resp);
			if (jsonObj.Bool("ok"))
			{
				num = jsonObj.Float("duration");
			}
		}
		if (num <= 0f)
		{
			calibSync = true;
			nudClipSec.Value = 10m;
			nudCalibSec.Value = 10m;
			calibSync = false;
			lblScriptStatus.Text = "读不到目标时长，先按前 10 秒处理；点「生成中文稿」会自动截取该片段。";
			return;
		}
		int val = ((!(num <= 10f)) ? 10 : Math.Max(4, (int)Math.Round(num)));
		val = Math.Min(20, Math.Max(4, val));
		calibSync = true;
		nudClipSec.Value = val;
		nudCalibSec.Value = val;
		calibSync = false;
		lblScriptStatus.Text = "目标约 " + num.ToString("0.0") + " 秒；默认只取前 " + val + " 秒（转写+取特征+朗读时长一致），可改「取前」秒数。点「生成中文稿」。";
		lblRecordStatus.Text = "朗读时长已自动设为 " + val + " 秒（可按稿件长度微调）；先到主通道选麦克风，再回来录音。";
	}

	private void RunCalib()
	{
		if (calibBusy)
		{
			return;
		}
		if (calibTargetPath.Length == 0 || !File.Exists(calibTargetPath))
		{
			lblDelta.Text = "请先选择目标音色录音。";
			return;
		}
		if (calibUserPath.Length == 0 || !File.Exists(calibUserPath))
		{
			lblDelta.Text = "请先照稿朗读并录音（③）。";
			return;
		}
		string text = txtScript.Text.Trim();
		if (text.Length == 0)
		{
			lblDelta.Text = "中文朗读稿为空：请先生成或填写②的中文稿。";
			return;
		}
		if (!EngineHealthy())
		{
			lblDelta.Text = "引擎未就绪，无法计算差值。";
			return;
		}
		string text2 = txtLoader.Text.Trim();
		if (text2.Length == 0)
		{
			text2 = loaderDir;
		}
		if (text2.Length == 0)
		{
			text2 = ResolveSiblingLoaderDir();
		}
		if (text2.Length > 0 && Directory.Exists(text2))
		{
			loaderDir = text2;
		}
		string s = "校准_" + Path.GetFileNameWithoutExtension(calibTargetPath) + "_" + DateTime.Now.ToString("MMdd_HHmmss");
		string json = "{\"target_path\":\"" + Esc(calibTargetPath) + "\",\"user_path\":\"" + Esc(calibUserPath) + "\",\"target_text\":\"" + Esc(text) + "\",\"user_text\":\"" + Esc(text) + "\",\"loader_dir\":\"" + Esc(loaderDir) + "\",\"slot_idx\":" + selectedSlotIdx + ",\"clip_start\":0,\"clip_sec\":" + (int)nudClipSec.Value + ",\"name\":\"" + Esc(s) + "\"}";
		calibBusy = true;
		btnRunCalib.Enabled = false;
		lblDelta.Text = "正在对比目标/本人声学特征并计算差值…（目标录音较长时需要几秒）";
		Thread thread = new Thread(() =>
		{
			string resp = Http.Post("http://127.0.0.1:1240/calibrate/run", json, 90000);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					OnRunDone(resp);
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnRunDone(string resp)
	{
		calibBusy = false;
		btnRunCalib.Enabled = true;
		if (resp == null)
		{
			lblDelta.Text = "计算失败：引擎无响应。";
			return;
		}
		JsonObj jsonObj = new JsonObj(resp);
		if (!jsonObj.Bool("ok"))
		{
			lblDelta.Text = "计算失败：" + jsonObj.Str("message");
			return;
		}
		string text = FixPath(jsonObj.Str("path"));
		if (text.Length == 0 || !File.Exists(text))
		{
			lblDelta.Text = "计算失败：未生成校准文件。";
			return;
		}
		calibPath = text;
		txtRef.Text = calibTargetPath;
		SaveConfig();
		float num = jsonObj.Float("f0_ratio");
		float num2 = jsonObj.Float("f1_ratio");
		float num3 = jsonObj.Float("f2_ratio");
		float num4 = jsonObj.Float("sc_delta_hz");
		float num5 = jsonObj.Float("gain_db");
		float num6 = jsonObj.Float("user_f0");
		float num7 = jsonObj.Float("target_f0");
		string text2 = ((num6 > 0f && num7 > 0f) ? ("f0 " + num6.ToString("0") + "→" + num7.ToString("0") + "Hz  ") : "") + "f0 ×" + num.ToString("0.000", CultureInfo.InvariantCulture) + " · F1 ×" + num2.ToString("0.000", CultureInfo.InvariantCulture) + " · F2 ×" + num3.ToString("0.000", CultureInfo.InvariantCulture) + " · 亮度 " + ((num4 >= 0f) ? "+" : "") + num4.ToString("0", CultureInfo.InvariantCulture) + "Hz · 增益 " + ((num5 >= 0f) ? "+" : "") + num5.ToString("0.0", CultureInfo.InvariantCulture) + "dB";
		float num8 = jsonObj.Float("src_f1_hz");
		float num9 = jsonObj.Float("dst_f1_hz");
		float num10 = jsonObj.Float("src_f2_hz");
		float num11 = jsonObj.Float("dst_f2_hz");
		if (num8 > 0f && num9 > 0f && num10 > 0f && num11 > 0f)
		{
			string text3 = text2;
			text2 = text3 + " · 共振峰 F1 " + num8.ToString("0") + "→" + num9.ToString("0") + " / F2 " + num10.ToString("0") + "→" + num11.ToString("0") + "Hz";
		}
		lblDelta.Text = text2;
		string text4 = jsonObj.Str("warning");
		if (text4.Length > 0)
		{
			lblRecordStatus.Text = "⚠ " + text4;
		}
		lblStatus.Text = "校准已启用：回主通道点「开始变声」（DSP 实时）";
		RefreshCalibUi();
	}

	private void ClearCalib()
	{
		if (!calibBusy)
		{
			StopAllForCalib();
			calibPath = "";
			SaveConfig();
			lblDelta.Text = "尚未生成差值。";
			lblStatus.Text = "已关闭校准：实时将直通原声";
			RefreshCalibUi();
		}
	}

	private void RefreshCalibUi()
	{
		if (lblCalibState == null)
		{
			return;
		}
		if (calibPath.Length > 0 && File.Exists(calibPath))
		{
			lblCalibState.Text = "当前已启用：" + Path.GetFileName(calibPath) + "（实时 DSP 会套用这组差值）";
			if (lblDelta != null && (lblDelta.Text.Length == 0 || lblDelta.Text == "尚未生成差值。"))
			{
				lblDelta.Text = "已载入校准：" + Path.GetFileName(calibPath) + "；可直接到主通道点「开始变声」。";
			}
		}
		else
		{
			lblCalibState.Text = "当前校准：未启用（实时会直通原声；请先完成 ①→④）";
		}
		if (lblCalibMic != null)
		{
			string text = SelName(cboInput);
			lblCalibMic.Text = "录音麦克风：" + ((text.Length > 0) ? (text + "（沿用主通道所选）") : "未选择，请先到主通道选麦克风");
		}
		if (txtCalibTarget != null && calibTargetPath.Length > 0 && txtCalibTarget.Text != calibTargetPath)
		{
			txtCalibTarget.Text = calibTargetPath;
		}
	}

	private void TryAutoDetectLoader()
	{
		if (!calibDetected && btnDetectLoader != null && btnDetectLoader.Enabled && EngineHealthy() && !((DateTime.Now - lastDetectTry).TotalSeconds < 5.0))
		{
			lastDetectTry = DateTime.Now;
			string text = txtLoader.Text.Trim();
			if (text.Length == 0)
			{
				text = loaderDir;
			}
			if (text.Length == 0)
			{
				text = ResolveSiblingLoaderDir();
			}
			if (text.Length != 0 && Directory.Exists(text))
			{
				DetectLoader(null, EventArgs.Empty);
			}
		}
	}

	private bool EngineHealthy()
	{
		return Http.Get("http://127.0.0.1:1240/health", 1500) != null;
	}

	private void StartEngine()
	{
		if (EngineHealthy() || engineStarting)
		{
			return;
		}
		if (!File.Exists(EnginePy))
		{
			lblEngine.Text = "引擎缺失：" + EnginePy;
			return;
		}
		engineStarting = true;
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = EnginePy;
			processStartInfo.Arguments = "\"" + EngineScript + "\"";
			processStartInfo.WorkingDirectory = AppDir;
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.RedirectStandardError = true;
			engineProc = Process.Start(processStartInfo);
			engineProc.OutputDataReceived += (object param0, DataReceivedEventArgs param1) =>
			{
			};
			engineProc.ErrorDataReceived += (object param0, DataReceivedEventArgs param1) =>
			{
			};
			engineProc.BeginOutputReadLine();
			engineProc.BeginErrorReadLine();
			lblEngine.Text = "引擎启动中…";
		}
		catch (Exception ex)
		{
			engineStarting = false;
			lblEngine.Text = "引擎启动失败：" + ex.Message;
		}
	}

	private void ToggleEngine()
	{
		if (EngineHealthy())
		{
			try
			{
				Http.Post("http://127.0.0.1:1240/stop", "{}", 2000);
			}
			catch
			{
			}
			try
			{
				Http.Post("http://127.0.0.1:1240/peer/stop", "{}", 2000);
			}
			catch
			{
			}
			KillEngineTree();
			lblEngine.Text = "引擎已停止";
			if (btnEngine != null)
			{
				btnEngine.Text = "启动引擎";
			}
		}
		else
		{
			StartEngine();
		}
	}

	private void KillEngineTree()
	{
		if (engineProc == null)
		{
			return;
		}
		try
		{
			if (!engineProc.HasExited)
			{
				try
				{
					ProcessStartInfo processStartInfo = new ProcessStartInfo();
					processStartInfo.FileName = "taskkill.exe";
					processStartInfo.Arguments = "/PID " + engineProc.Id + " /T /F";
					processStartInfo.UseShellExecute = false;
					processStartInfo.CreateNoWindow = true;
					processStartInfo.WindowStyle = ProcessWindowStyle.Hidden;
					Process process = Process.Start(processStartInfo);
					process.WaitForExit(1500);
				}
				catch
				{
					try
					{
						engineProc.Kill();
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		engineProc = null;
	}

	private void PollLoop()
	{
		while (pollRunning)
		{
			string health = Http.Get("http://127.0.0.1:1240/health", 1500);
			string status = null;
			string peer = null;
			string monitor = null;
			if (health != null)
			{
				status = Http.Get("http://127.0.0.1:1240/status", 1500);
				peer = Http.Get("http://127.0.0.1:1240/peer/status", 1500);
				monitor = Http.Get("http://127.0.0.1:1240/monitor/status", 1500);
			}
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					ApplyPoll(health, status, peer, monitor);
				}));
			}
			catch
			{
			}
			Thread.Sleep(1000);
		}
	}

	private void ApplyPoll(string health, string status, string peer, string monitor)
	{
		if (!pollRunning || IsDisposed)
		{
			return;
		}
		CheckRefHandoff();
		if (health != null)
		{
			engineStarting = false;
			JsonObj jsonObj = new JsonObj(health);
			string text = jsonObj.Str("device");
			if (text.Length == 0)
			{
				text = "cpu";
			}
			if (text == "dsp-numpy")
			{
				text = "CPU";
			}
			else if (text.StartsWith("cuda"))
			{
				text = "GPU";
			}
			string text2 = "引擎已就绪（" + text + "）";
			if (lblEngine.Text != text2)
			{
				lblEngine.Text = text2;
			}
			if (btnEngine.Text != "停止引擎")
			{
				btnEngine.Text = "停止引擎";
			}
			string text3 = BuildFingerprint(jsonObj);
			if (text3 != deviceFingerprint)
			{
				deviceFingerprint = text3;
				if (!mainRunning && !peerRunning)
				{
					LoadDevicesPreserving(preserve: true);
				}
				else
				{
					devicesLoaded = true;
				}
			}
			else if (!devicesLoaded)
			{
				LoadDevicesPreserving(preserve: false);
			}
			if (monitor != null)
			{
				JsonObj jsonObj2 = new JsonObj(monitor);
				if (monitorRunning = jsonObj2.Bool("running"))
				{
					mtrIn.SetLevel(jsonObj2.Float("level_in"));
					mtrOut.SetLevel(jsonObj2.Float("level_out"));
					string text4 = jsonObj2.Str("message");
					if (LooksLikeSpeaker(SelName(cboMonitor)))
					{
						text4 += " · 外放会被麦克风再次拾回形成回音，请戴耳机";
					}
					if (lblMonStatus != null)
					{
						lblMonStatus.Text = text4;
					}
					if (lblInfer != null)
					{
						string text5 = "分块 " + jsonObj2.NumText("chunk_ms") + "ms · 推理 " + jsonObj2.NumText("infer_ms") + "ms/块";
						if (lblInfer.Text != text5)
						{
							lblInfer.Text = text5;
						}
					}
					if (btnMonTest != null)
					{
						btnMonTest.Text = "停止耳返测试";
					}
					btnStart.Enabled = true;
					btnStop.Enabled = false;
				}
				else
				{
					if (lblMonStatus != null)
					{
						lblMonStatus.Text = "";
					}
					if (btnMonTest != null)
					{
						btnMonTest.Text = "开始耳返测试";
					}
				}
			}
			if (status != null)
			{
				JsonObj jsonObj3 = new JsonObj(status);
				bool flag = (mainRunning = jsonObj3.Bool("running"));
				if (!monitorRunning)
				{
					float level = jsonObj3.Float("level_in");
					float level2 = jsonObj3.Float("level_out");
					mtrIn.SetLevel(level);
					mtrOut.SetLevel(level2);
					bool flag2 = jsonObj3.Str("engine") == "meanvc2" || SelVal(cboEngine) == "meanvc2";
					string text6;
					if (flag)
					{
						text6 = (flag2 ? ("声音延迟约 " + ((jsonObj3.Float("est_ms") > 0f) ? ((double)jsonObj3.Float("est_ms") / 1000.0).ToString("0.00") : "0.3") + " 秒") : ("分块 " + jsonObj3.NumText("chunk_ms") + "ms · 推理 " + jsonObj3.NumText("infer_ms") + "ms/块"));
					}
					else
					{
						text6 = "";
					}
					if (lblInfer.Text != text6)
					{
						lblInfer.Text = text6;
					}
				}
				bool flag3 = jsonObj3.Str("engine") == "meanvc2" || SelVal(cboEngine) == "meanvc2";
				string text7;
				if (flag)
				{
					text7 = (flag3 ? ("运行中：音色 " + FriendlyVoiceName(txtRef.Text) + " · 在微信/游戏里把麦克风选成「美声」") : ("运行中：" + jsonObj3.Str("message")));
				}
				else if (monitorRunning)
				{
					text7 = ((lblMonStatus != null && lblMonStatus.Text.Length > 0) ? lblMonStatus.Text : "耳返测试中");
				}
				else
				{
					text7 = "就绪";
				}
				if (lblStatus.Text != text7)
				{
					lblStatus.Text = text7;
				}
				btnStart.Enabled = !flag;
				btnStop.Enabled = flag || peerRunning || monitorRunning;
			}
			if (peer != null)
			{
				JsonObj jsonObj4 = new JsonObj(peer);
				peerRunning = jsonObj4.Bool("running");
				peerInferMs = jsonObj4.NumText("infer_ms");
				string text8 = FixPath(jsonObj4.Str("captured"));
				if (text8.Length > 0 && File.Exists(text8) && peerCapturedPath.Length == 0 && !capturingPeer)
				{
					peerCapturedPath = text8;
					cfg["peer_captured"] = text8;
				}
			}
			if (!capturingPeer)
			{
				btnCapturePeer.Enabled = true;
				btnStopPeer.Enabled = peerRunning;
				btnStop.Enabled = mainRunning || peerRunning;
				UpdatePeerStatusLabel();
			}
			else
			{
				btnCapturePeer.Enabled = false;
				btnStopPeer.Enabled = false;
			}
		}
		else
		{
			mainRunning = false;
			peerRunning = false;
			if (btnCapturePeer != null)
			{
				btnCapturePeer.Enabled = false;
			}
			if (btnStopPeer != null)
			{
				btnStopPeer.Enabled = false;
			}
			if (engineProc != null && engineProc.HasExited)
			{
				engineStarting = false;
				lblEngine.Text = "引擎已退出";
				engineProc = null;
			}
			else if (!engineStarting)
			{
				lblEngine.Text = "引擎：未启动";
			}
			if (btnEngine.Text != "启动引擎")
			{
				btnEngine.Text = "启动引擎";
			}
		}
	}

	private void LoadDevices()
	{
		LoadDevicesPreserving(preserve: false);
	}

	private string FetchDeviceJson()
	{
		if (!mainRunning && !peerRunning)
		{
			string text = Http.Post("http://127.0.0.1:1240/refresh", "{}", 1500);
			if (text != null && text.Contains("\"inputs\""))
			{
				return text;
			}
		}
		return Http.Get("http://127.0.0.1:1240/health", 1500);
	}

	private static void AddUnique(FxCombo cbo, HashSet<string> seen, string name)
	{
		if (!string.IsNullOrEmpty(name) && !seen.Contains(name))
		{
			seen.Add(name);
			cbo.Items.Add(new DeviceItem
			{
				Name = name
			});
		}
	}

	private void AttachDeviceRefresh(FxCombo c)
	{
		c.DropDown += (object param0, EventArgs param1) =>
		{
			if (!mainRunning && !peerRunning)
			{
				LoadDevicesPreserving(preserve: true);
			}
		};
	}

	private void LoadDevicesPreserving(bool preserve)
	{
		string text = FetchDeviceJson();
		if (text == null)
		{
			return;
		}
		JsonObj jsonObj = new JsonObj(text);
		string text2 = (preserve ? SelName(cboInput) : "");
		string text3 = (preserve ? SelName(cboMonitor) : "");
		string text4 = (preserve ? SelName(cboCable) : "");
		string text5 = (preserve ? SelName(cboPeerIn) : "");
		string text6 = (preserve ? SelName(cboPeerOut) : "");
		string text7 = CfgGet("input", "");
		string text8 = CfgGet("monitor", "");
		string text9 = CfgGet("cable", "");
		string text10 = CfgGet("peer_input", "");
		string text11 = CfgGet("peer_output", "");
		cboInput.Items.Clear();
		cboMonitor.Items.Clear();
		cboCable.Items.Clear();
		cboPeerIn.Items.Clear();
		cboPeerOut.Items.Clear();
		List<JsonObj> list = jsonObj.List("inputs");
		List<JsonObj> list2 = jsonObj.List("outputs");
		HashSet<string> seen = new HashSet<string>();
		HashSet<string> seen2 = new HashSet<string>();
		HashSet<string> seen3 = new HashSet<string>();
		HashSet<string> seen4 = new HashSet<string>();
		HashSet<string> seen5 = new HashSet<string>();
		foreach (JsonObj item in list)
		{
			string name = item.Str("name");
			AddUnique(cboInput, seen, name);
			AddUnique(cboPeerIn, seen2, name);
		}
		foreach (JsonObj item2 in list2)
		{
			string name2 = item2.Str("name");
			AddUnique(cboMonitor, seen3, name2);
			AddUnique(cboCable, seen4, name2);
			AddUnique(cboPeerOut, seen5, name2);
		}
		SelectByNameAny(cboInput, text2, text7);
		SelectByNameAny(cboMonitor, text3, text8);
		SelectByNameAny(cboCable, text4, text9, CfgGet("vc_out_name", ""), "CABLE Input", "Virtual Cable");
		SelectByNameAny(cboPeerIn, text5, text10, CfgGet("vc_mic_name", ""), "CABLE Output", "Virtual Cable");
		SelectByNameAny(cboPeerOut, text6, text11, "扬声器");
		devicesLoaded = true;
	}

	private static string FirstNonEmpty(params string[] vals)
	{
		foreach (string text in vals)
		{
			if (text != null && text.Trim().Length > 0)
			{
				return text;
			}
		}
		return "";
	}

	private static string BuildFingerprint(JsonObj j)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (JsonObj item in j.List("inputs"))
		{
			stringBuilder.Append("I:").Append(item.Str("name")).Append(";");
		}
		foreach (JsonObj item2 in j.List("outputs"))
		{
			stringBuilder.Append("O:").Append(item2.Str("name")).Append(";");
		}
		return stringBuilder.ToString();
	}

	private static bool IsMapperDeviceName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		string text = name.ToLowerInvariant();
		if (!text.Contains("映射器") && !text.Contains("sound mapper") && !text.Contains("primary sound"))
		{
			return text.Contains("主声音");
		}
		return true;
	}

	private static void SelectByNameAny(FxCombo cbo, params string[] names)
	{
		foreach (string value in names)
		{
			if (string.IsNullOrEmpty(value))
			{
				continue;
			}
			foreach (DeviceItem item in cbo.Items)
			{
				if (item.Name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					cbo.SelectedItem = item;
					return;
				}
			}
		}
		foreach (DeviceItem item2 in cbo.Items)
		{
			if (!IsMapperDeviceName(item2.Name))
			{
				cbo.SelectedItem = item2;
				return;
			}
		}
		if (cbo.Items.Count > 0)
		{
			cbo.SelectedIndex = 0;
		}
	}

	private string Esc(string s)
	{
		return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
	}

	private string EffectiveMyRef()
	{
		if (chkUsePeerVoice != null && chkUsePeerVoice.Checked && peerCapturedPath.Length > 0 && File.Exists(peerCapturedPath))
		{
			return peerCapturedPath;
		}
		return txtRef.Text.Trim();
	}

	private static string SelName(FxCombo cbo)
	{
		if (cbo.SelectedItem != null)
		{
			return ((DeviceItem)cbo.SelectedItem).Name;
		}
		return "";
	}

	private static string SelVal(FxCombo cbo)
	{
		MonSourceItem monSourceItem = ((cbo == null) ? null : (cbo.SelectedItem as MonSourceItem));
		if (monSourceItem != null)
		{
			return monSourceItem.Value;
		}
		return "";
	}

	private static string FriendlyVoiceName(string path)
	{
		string text = Path.GetFileNameWithoutExtension(path);
		if (text.EndsWith("_clean", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 6);
		}
		if (text.EndsWith("_raw", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 4);
		}
		if (text.StartsWith("01_"))
		{
			text = text.Substring(3);
		}
		if (text.Length > 24)
		{
			text = text.Substring(0, 24) + "…";
		}
		return text;
	}

	private void ToggleAdvanced()
	{
		advancedVisible = !advancedVisible;
		grpParam.Visible = advancedVisible;
		grpCtl.Location = new Point(0, advancedVisible ? 362 : 270);
		lblChunk.Visible = advancedVisible;
		nudChunk.Visible = advancedVisible;
		lblOverlap.Visible = advancedVisible;
		nudOverlap.Visible = advancedVisible;
		lblMonRow.Visible = advancedVisible;
		cboMonSource.Visible = advancedVisible;
		btnMonTest.Visible = advancedVisible;
		lblMonStatus.Visible = advancedVisible;
		btnAdvanced.Text = (advancedVisible ? "收起高级 ▾" : "高级设置 ▸");
	}

	private static string VoiceGroupKey(string path)
	{
		string text = Path.GetFileNameWithoutExtension(path);
		if (text.EndsWith("_clean", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 6);
		}
		if (text.EndsWith("_raw", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 4);
		}
		int num = text.LastIndexOf('_');
		if (num > 0)
		{
			bool flag = num < text.Length - 1;
			for (int i = num + 1; i < text.Length; i++)
			{
				if (!char.IsDigit(text[i]))
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				text = text.Substring(0, num);
			}
		}
		return text;
	}

	private void LoadVoiceList()
	{
		if (cboVoice == null)
		{
			return;
		}
		string path = Path.Combine(AppDir, "数据", "音色提取");
		string text = txtRef.Text.Trim();
		voiceLoading = true;
		try
		{
			cboVoice.Items.Clear();
			List<string> list = new List<string>();
			if (Directory.Exists(path))
			{
				list.AddRange(Directory.GetFiles(path, "*.wav"));
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in list)
			{
				string text2 = VoiceGroupKey(item);
				bool flag = item.EndsWith("_raw.wav", StringComparison.OrdinalIgnoreCase);
				if (!dictionary.TryGetValue(text2, out var value))
				{
					if (!flag || !Directory.GetFiles(path, text2 + "*").Length.Equals(0))
					{
						dictionary[text2] = item;
					}
					continue;
				}
				bool flag2 = value.EndsWith("_raw.wav", StringComparison.OrdinalIgnoreCase);
				if (flag2 && !flag)
				{
					dictionary[text2] = item;
				}
				else if ((flag2 || !flag) && File.GetLastWriteTime(item) > File.GetLastWriteTime(value))
				{
					dictionary[text2] = item;
				}
			}
			foreach (string item2 in list)
			{
				string key = VoiceGroupKey(item2);
				if (!dictionary.ContainsKey(key) && !item2.EndsWith("_raw.wav", StringComparison.OrdinalIgnoreCase))
				{
					dictionary[key] = item2;
				}
			}
			List<string> list2 = new List<string>(dictionary.Values);
			list2.Sort((string a, string b) =>
			{
				int num4 = TrailingNumber(a);
				int num5 = TrailingNumber(b);
				return (num4 != num5) ? num4.CompareTo(num5) : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
			});
			int num = -1;
			foreach (string item3 in list2)
			{
				VoiceItem voiceItem = new VoiceItem();
				voiceItem.Path = item3;
				voiceItem.Label = FriendlyVoiceName(item3);
				int num2 = cboVoice.Items.Add(voiceItem);
				if (text.Length > 0 && string.Equals(Path.GetFullPath(item3), Path.GetFullPath(text), StringComparison.OrdinalIgnoreCase))
				{
					num = num2;
				}
			}
			if (cboVoice.Items.Count == 0)
			{
				VoiceItem voiceItem2 = new VoiceItem();
				voiceItem2.Label = "（还没有音色）先点「音色提取器」导出，或点「选择wav…」";
				voiceItem2.Path = "";
				cboVoice.Items.Add(voiceItem2);
				cboVoice.SelectedIndex = 0;
			}
			else
			{
				if (num < 0 && text.Length > 0)
				{
					string key2 = VoiceGroupKey(text);
					if (dictionary.TryGetValue(key2, out var value2))
					{
						for (int num3 = 0; num3 < cboVoice.Items.Count; num3++)
						{
							if (cboVoice.Items[num3] is VoiceItem voiceItem3 && string.Equals(voiceItem3.Path, value2, StringComparison.OrdinalIgnoreCase))
							{
								num = num3;
								break;
							}
						}
						if (num >= 0)
						{
							txtRef.Text = value2;
						}
					}
					else if (File.Exists(text))
					{
						VoiceItem voiceItem4 = new VoiceItem();
						voiceItem4.Path = text;
						voiceItem4.Label = "当前：" + FriendlyVoiceName(text);
						num = cboVoice.Items.Add(voiceItem4);
					}
				}
				if (num < 0)
				{
					num = 0;
				}
				cboVoice.SelectedIndex = num;
				if (cboVoice.SelectedItem is VoiceItem voiceItem5 && voiceItem5.Path.Length > 0 && (txtRef.Text.Trim().Length == 0 || !File.Exists(txtRef.Text.Trim())))
				{
					txtRef.Text = voiceItem5.Path;
				}
			}
		}
		catch
		{
		}
		voiceLoading = false;
		RefreshEnvHint();
	}

	private static int TrailingNumber(string path)
	{
		string text = Path.GetFileNameWithoutExtension(path);
		if (text.EndsWith("_clean", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 6);
		}
		if (text.EndsWith("_raw", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - 4);
		}
		int num = text.LastIndexOf('_');
		if (num > 0 && int.TryParse(text.Substring(num + 1), out var result))
		{
			return result;
		}
		return 999;
	}

	private void SelectVoiceByPath(string path)
	{
		if (cboVoice == null)
		{
			return;
		}
		voiceLoading = true;
		try
		{
			int num = -1;
			for (int i = 0; i < cboVoice.Items.Count; i++)
			{
				if (cboVoice.Items[i] is VoiceItem voiceItem && voiceItem.Path.Length > 0 && string.Equals(voiceItem.Path, path, StringComparison.OrdinalIgnoreCase))
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				VoiceItem voiceItem2 = new VoiceItem();
				voiceItem2.Path = path;
				voiceItem2.Label = "当前：" + FriendlyVoiceName(path);
				num = cboVoice.Items.Add(voiceItem2);
			}
			cboVoice.SelectedIndex = num;
		}
		catch
		{
		}
		voiceLoading = false;
	}

	private static string FriendlyStartError(string msg)
	{
		if (string.IsNullOrEmpty(msg))
		{
			return "操作失败，请稍后重试。";
		}
		if (msg.IndexOf("PortAudio", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("Error starting stream", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "音频设备被占用或不可用：请关闭其他录音/变声软件，检查麦克风/耳机后重试；也可点『高级设置』换一个输出设备。";
		}
		if (msg.IndexOf("MeanVC2", StringComparison.OrdinalIgnoreCase) >= 0 && (msg.IndexOf("模型", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("ONNX", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("content_160ms", StringComparison.OrdinalIgnoreCase) >= 0))
		{
			return "变声模型未就绪：请确认模型装载器里的 MeanVC2 模型完整（可联系维护）。";
		}
		if (msg.IndexOf("参考", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("wav", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "还没有可用的目标音色：请先选择参考 wav，或点「音色提取器」导出目标人声。";
		}
		if (msg.IndexOf("当前不是 MeanVC2", StringComparison.OrdinalIgnoreCase) >= 0 || msg.IndexOf("尚未运行", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "当前没有在运行 MeanVC2 变声；请先点「开始变声」。";
		}
		if (msg.IndexOf("找不到所选", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "找不到所选麦克风/输出设备：请检查设备是否插好，或点「刷新设备」后重新选择。";
		}
		return msg;
	}

	private void ApplyVoicePath(string path, bool showErrors)
	{
		path = (path ?? "").Trim();
		if (path.Length == 0 || !File.Exists(path))
		{
			if (showErrors)
			{
				MessageBox.Show("还没有选择目标音色：请从下拉框选一个，或点「选择wav…」；也可以先点上方「音色提取器」导出目标人声。", "麦克风美声");
			}
			lblStatus.Text = "还没有选择目标音色";
			return;
		}
		txtRef.Text = path;
		SelectVoiceByPath(path);
		RefreshEnvHint();
		if (mainRunning && SelVal(cboEngine) == "meanvc2")
		{
			string text = Http.Post("http://127.0.0.1:1240/reference", "{\"ref_path\":\"" + Esc(path) + "\"}", 30000);
			if (text == null)
			{
				lblStatus.Text = "切换音色失败：引擎无响应";
				return;
			}
			JsonObj jsonObj = new JsonObj(text);
			if (!jsonObj.Bool("ok"))
			{
				string text2 = FriendlyStartError(jsonObj.Str("message"));
				lblStatus.Text = "切换音色失败：" + text2;
				if (showErrors)
				{
					MessageBox.Show("切换音色失败：" + text2, "麦克风美声");
				}
				return;
			}
			lblStatus.Text = "已切换音色：" + FriendlyVoiceName(path) + "（约 " + jsonObj.Float("spk_ms").ToString("0") + " ms）";
		}
		else
		{
			lblStatus.Text = "已选择音色：" + FriendlyVoiceName(path) + "；点「开始变声」";
		}
		SaveConfig();
	}

	private void OnVoiceSelected(object sender, EventArgs e)
	{
		if (!voiceLoading && cboVoice.SelectedItem is VoiceItem voiceItem)
		{
			if (voiceItem.Path.Length == 0)
			{
				lblStatus.Text = "还没有音色：先点「音色提取器」导出目标人声，或点「选择wav…」";
			}
			else
			{
				ApplyVoicePath(voiceItem.Path, showErrors: false);
			}
		}
	}

	private void SwitchReference(object sender, EventArgs e)
	{
		ApplyVoicePath(txtRef.Text, showErrors: true);
	}

	private void StartVc(object sender, EventArgs e)
	{
		if (StartVcInternal(showErrors: true))
		{
			StopPeer();
		}
	}

	private bool StartVcInternal(bool showErrors)
	{
		string text = EffectiveMyRef();
		string s = "meanvc2";
		bool flag = true;
		string s2 = "120ms";
		lblRefHint.Text = "选好音色 →「应用音色」→「开始变声」；在微信/游戏里把麦克风选成「美声」即可。外放耳返会回声，建议戴耳机。";
		if (text.Length == 0 || !File.Exists(text))
		{
			if (showErrors)
			{
				MessageBox.Show("还没有目标音色。\n请先在上方「① 目标音色」下拉框里选一个；如果没有，点「音色提取器」导出目标人声，或点「选择wav…」。", "麦克风美声");
			}
			lblStatus.Text = "还没有选择目标音色";
			return false;
		}
		if (ResolveMeanVC2Dir().Length == 0)
		{
			if (showErrors)
			{
				LocateModelLoader(showErrors: true);
			}
			if (ResolveMeanVC2Dir().Length == 0)
			{
				if (showErrors)
				{
					MessageBox.Show("还没有找到 MeanVC2 模型。\n请确认模型装载器已安装，再点「开始变声」按提示选择模型位置。", "麦克风美声");
				}
				lblStatus.Text = "未找到 MeanVC2 模型，请点底部提示选择模型位置";
				RefreshEnvHint();
				return false;
			}
		}
		if (!EngineHealthy())
		{
			if (showErrors)
			{
				MessageBox.Show("变声引擎还没准备好：请等几秒再点「开始变声」；如果一直不行，点右上角「启动引擎」，再等 20 秒左右。", "麦克风美声");
			}
			lblStatus.Text = "引擎尚未就绪";
			return false;
		}
		string s3 = SelName(cboInput);
		string text2 = SelName(cboMonitor);
		string text3 = SelName(cboCable);
		if (chkMonitor.Checked && chkCable.Checked && text2.Length > 0 && text3.Length > 0 && string.Equals(text2, text3, StringComparison.OrdinalIgnoreCase) && showErrors)
		{
			MessageBox.Show("耳返输出与虚拟麦克风选到了同一设备，软件已自动合并为一路输出，不会重复播放。\n若仍听到回音，一般是音箱外放被麦克风再次拾回，请把耳返改戴耳机。", "麦克风美声");
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{");
		stringBuilder.Append("\"ref_path\":\"" + Esc(text) + "\",");
		stringBuilder.Append("\"calib_path\":\"" + Esc(calibPath) + "\",");
		stringBuilder.Append("\"input\":\"" + Esc(s3) + "\",");
		stringBuilder.Append("\"monitor\":\"" + Esc(text2) + "\",");
		stringBuilder.Append("\"cable\":\"" + Esc(text3) + "\",");
		stringBuilder.Append("\"monitor_on\":" + (chkMonitor.Checked ? "true" : "false") + ",");
		stringBuilder.Append("\"cable_on\":" + (chkCable.Checked ? "true" : "false") + ",");
		stringBuilder.Append("\"tau\":" + ((double)tbTau.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"chunk_sec\":" + nudChunk.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"overlap_sec\":" + nudOverlap.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"gain\":" + nudGain.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"engine\":\"" + Esc(s) + "\",");
		stringBuilder.Append("\"model_dir\":\"" + Esc(ResolveMeanVC2Dir()) + "\",");
		stringBuilder.Append("\"loader_dir\":\"" + Esc(ResolveLoaderDir()) + "\",");
		stringBuilder.Append("\"vc_preset\":\"" + Esc(s2) + "\",");
		stringBuilder.Append("\"vc_steps\":3");
		stringBuilder.Append("}");
		btnStart.Enabled = false;
		btnStop.Enabled = true;
		lblStatus.Text = (flag ? "正在启动变声（首次加载模型约 8 秒，请稍等）..." : "正在启动变声...");
		Application.DoEvents();
		string text4 = Http.Post("http://127.0.0.1:1240/start", stringBuilder.ToString(), flag ? 60000 : 8000);
		if (text4 == null)
		{
			btnStart.Enabled = true;
			btnStop.Enabled = false;
			lblStatus.Text = "启动变声失败：引擎无响应，请稍后重试";
			return false;
		}
		JsonObj jsonObj = new JsonObj(text4);
		if (!jsonObj.Bool("ok"))
		{
			string text5 = FriendlyStartError(jsonObj.Str("message"));
			btnStart.Enabled = true;
			btnStop.Enabled = false;
			lblStatus.Text = "启动失败：" + text5;
			if (showErrors)
			{
				MessageBox.Show("启动失败：" + text5, "麦克风美声");
			}
			return false;
		}
		mainRunning = true;
		if (flag)
		{
			lblStatus.Text = "运行中：音色 " + FriendlyVoiceName(text) + " · 在微信/游戏把麦克风选成「美声」";
		}
		try
		{
			Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 1500);
		}
		catch
		{
		}
		monitorRunning = false;
		SaveConfig();
		return true;
	}

	private void StopVc(object sender, EventArgs e)
	{
		Http.Post("http://127.0.0.1:1240/stop", "{}", 2000);
		Http.Post("http://127.0.0.1:1240/peer/stop", "{}", 2000);
		Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 2000);
		mainRunning = false;
		peerRunning = false;
		monitorRunning = false;
		SaveConfig();
	}

	private void ToggleMonitor(object sender, EventArgs e)
	{
		if (monitorRunning)
		{
			Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 2000);
			monitorRunning = false;
			btnMonTest.Text = "开始耳返测试";
			lblMonStatus.Text = "";
			SaveConfig();
			return;
		}
		if (!EngineHealthy())
		{
			MessageBox.Show("引擎尚未就绪，请先启动引擎并等待就绪。");
			return;
		}
		string text = ((!(cboMonSource.SelectedItem is MonSourceItem monSourceItem)) ? "raw" : monSourceItem.Value);
		string s = EffectiveMyRef();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{");
		stringBuilder.Append("\"input\":\"" + Esc(SelName(cboInput)) + "\",");
		stringBuilder.Append("\"monitor\":\"" + Esc(SelName(cboMonitor)) + "\",");
		stringBuilder.Append("\"source\":\"" + text + "\",");
		stringBuilder.Append("\"ref_path\":\"" + Esc(s) + "\",");
		stringBuilder.Append("\"calib_path\":\"" + Esc(calibPath) + "\",");
		stringBuilder.Append("\"tau\":" + ((double)tbTau.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"chunk_sec\":" + nudChunk.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"overlap_sec\":" + nudOverlap.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"gain\":" + nudGain.Value.ToString("0.00", CultureInfo.InvariantCulture));
		stringBuilder.Append("}");
		string text2 = Http.Post("http://127.0.0.1:1240/monitor/start", stringBuilder.ToString(), 8000);
		if (text2 == null)
		{
			lblMonStatus.Text = "启动耳返失败：无响应";
			return;
		}
		JsonObj jsonObj = new JsonObj(text2);
		if (!jsonObj.Bool("ok"))
		{
			lblMonStatus.Text = "启动失败：" + jsonObj.Str("message");
			MessageBox.Show("启动耳返失败：" + jsonObj.Str("message"));
			return;
		}
		monitorRunning = true;
		btnMonTest.Text = "停止耳返测试";
		string text3 = ((text == "raw") ? "耳返测试中（干声）" : "耳返测试中（转换音色）");
		if (LooksLikeSpeaker(SelName(cboMonitor)))
		{
			text3 += " · 外放会被麦克风再次拾回形成回音，请戴耳机";
		}
		lblMonStatus.Text = text3;
		lblStatus.Text = text3;
		SaveConfig();
	}

	private void BeginCapturePeer()
	{
		if (capturingPeer)
		{
			return;
		}
		if (!EngineHealthy())
		{
			lblPeerStatus.Text = "对方音色：引擎未就绪，无法抓取";
			return;
		}
		string text = SelName(cboPeerIn);
		if (text.Length == 0)
		{
			lblPeerStatus.Text = "请先选择「对方声音来源」设备";
			return;
		}
		double num = (double)nudPeerSec.Value;
		capturingPeer = true;
		peerNote = "";
		btnCapturePeer.Enabled = false;
		btnStopPeer.Enabled = false;
		lblPeerStatus.Text = "正在抓取对方音色（" + num.ToString("0.0", CultureInfo.InvariantCulture) + " 秒）… 请让对方说话或播放声音";
		string json = "{\"input\":\"" + Esc(text) + "\",\"seconds\":" + num.ToString("0.0", CultureInfo.InvariantCulture) + "}";
		int timeout = (int)(num * 1000.0) + 30000;
		Thread thread = new Thread(() =>
		{
			string resp = Http.Post("http://127.0.0.1:1240/peer/capture", json, timeout);
			try
			{
				BeginInvoke((MethodInvoker)(() =>
				{
					OnCaptureDone(resp);
				}));
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void OnCaptureDone(string resp)
	{
		capturingPeer = false;
		btnCapturePeer.Enabled = true;
		if (resp == null)
		{
			peerNote = "抓取失败：无响应";
			lblPeerStatus.Text = peerNote;
			return;
		}
		JsonObj jsonObj = new JsonObj(resp);
		if (!jsonObj.Bool("ok"))
		{
			peerNote = "抓取失败：" + jsonObj.Str("message");
			lblPeerStatus.Text = peerNote;
			return;
		}
		string text = FixPath(jsonObj.Str("path"));
		if (text.Length == 0 || !File.Exists(text))
		{
			peerNote = "抓取失败：未生成音色文件";
			lblPeerStatus.Text = peerNote;
			return;
		}
		List<JsonObj> list = jsonObj.List("speakers");
		List<KeyValuePair<string, string>> list2 = new List<KeyValuePair<string, string>>();
		for (int i = 0; i < list.Count; i++)
		{
			string text2 = FixPath(list[i].Str("path"));
			if (text2.Length != 0)
			{
				float num = list[i].Float("share");
				string text3 = list[i].Str("label") + " · " + list[i].NumText("speech") + "s · " + (int)Math.Round(num * 100f) + "%";
				if (list2.Count == 0)
				{
					text3 += "（主）";
				}
				list2.Add(new KeyValuePair<string, string>(text3, text2));
			}
		}
		if (list2.Count == 0)
		{
			list2.Add(new KeyValuePair<string, string>("当前音色", text));
		}
		peerCapturedPath = text;
		cfg["peer_captured"] = text;
		FillPeerSpeakers(list2, text);
		string text4 = jsonObj.Str("channel");
		string text5 = ((list2.Count > 1) ? ("多人：" + list2.Count + " 个说话人，已只保留所选说话人音色") : "");
		if (text4.Length > 0)
		{
			if (text5.Length > 0)
			{
				text5 += " · ";
			}
			text5 = text5 + "抓取声道：" + text4;
		}
		peerNote = text5;
		bool flag = jsonObj.Bool("was_running");
		SaveConfig();
		if (chkUsePeerVoice.Checked && mainRunning)
		{
			StartVcInternal(showErrors: false);
		}
		if (chkPeerConvert.Checked && flag)
		{
			StartPeer();
		}
		UpdatePeerStatusLabel();
	}

	private void StartPeer()
	{
		if (calibPath.Length <= 0 || !File.Exists(calibPath))
		{
			peerNote = "对方变声未启动：请先在「音色校准」生成并启用差值";
			lblPeerStatus.Text = peerNote;
			return;
		}
		string s = txtRef.Text.Trim();
		string text = SelName(cboPeerIn);
		string text2 = SelName(cboPeerOut);
		if (text.Length == 0 || text2.Length == 0)
		{
			peerNote = "对方变声未启动：请选择「对方声音来源」与「播放到」设备";
			lblPeerStatus.Text = peerNote;
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{");
		stringBuilder.Append("\"ref_path\":\"" + Esc(s) + "\",");
		stringBuilder.Append("\"calib_path\":\"" + Esc(calibPath) + "\",");
		stringBuilder.Append("\"input\":\"" + Esc(text) + "\",");
		stringBuilder.Append("\"output\":\"" + Esc(text2) + "\",");
		stringBuilder.Append("\"tau\":" + ((double)tbTau.Value / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"chunk_sec\":" + nudChunk.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"overlap_sec\":" + nudOverlap.Value.ToString("0.00", CultureInfo.InvariantCulture) + ",");
		stringBuilder.Append("\"gain\":" + nudGain.Value.ToString("0.00", CultureInfo.InvariantCulture));
		stringBuilder.Append("}");
		string text3 = Http.Post("http://127.0.0.1:1240/peer/start", stringBuilder.ToString(), 20000);
		if (text3 == null)
		{
			peerNote = "对方变声启动失败：无响应";
			lblPeerStatus.Text = peerNote;
			return;
		}
		JsonObj jsonObj = new JsonObj(text3);
		if (!jsonObj.Bool("ok"))
		{
			peerNote = "对方变声启动失败：" + jsonObj.Str("message");
			lblPeerStatus.Text = peerNote;
			return;
		}
		peerNote = "";
		peerRunning = true;
		try
		{
			Http.Post("http://127.0.0.1:1240/monitor/stop", "{}", 1500);
		}
		catch
		{
		}
		monitorRunning = false;
		SaveConfig();
	}

	private void StopPeer()
	{
		Http.Post("http://127.0.0.1:1240/peer/stop", "{}", 2000);
		peerRunning = false;
		if (!capturingPeer)
		{
			UpdatePeerStatusLabel();
		}
	}

	private static string FixPath(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		return s.Replace("\\\\", "\\");
	}

	private void FillPeerSpeakers(List<KeyValuePair<string, string>> items, string selectedPath)
	{
		fillingSpeakers = true;
		cboPeerSpeaker.Items.Clear();
		int selectedIndex = 0;
		for (int i = 0; i < items.Count; i++)
		{
			SpeakerItem speakerItem = new SpeakerItem();
			speakerItem.Label = items[i].Key;
			speakerItem.Path = items[i].Value;
			SpeakerItem o = speakerItem;
			cboPeerSpeaker.Items.Add(o);
			if (selectedPath.Length > 0 && string.Equals(items[i].Value, selectedPath, StringComparison.OrdinalIgnoreCase))
			{
				selectedIndex = i;
			}
		}
		if (cboPeerSpeaker.Items.Count > 0)
		{
			cboPeerSpeaker.SelectedIndex = selectedIndex;
		}
		fillingSpeakers = false;
	}

	private void LoadPeerSpeakersFromCfg()
	{
		string text = CfgGet("peer_speakers", "");
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		if (text.Length > 0)
		{
			string[] array = text.Split(new string[1] { "||" }, StringSplitOptions.RemoveEmptyEntries);
			foreach (string text2 in array)
			{
				int num = text2.IndexOf('|');
				if (num > 0)
				{
					string text3 = text2.Substring(num + 1);
					if (text3.Length != 0 && File.Exists(text3))
					{
						list.Add(new KeyValuePair<string, string>(text2.Substring(0, num), text3));
					}
				}
			}
		}
		if (list.Count == 0 && peerCapturedPath.Length > 0 && File.Exists(peerCapturedPath))
		{
			list.Add(new KeyValuePair<string, string>("当前音色", peerCapturedPath));
		}
		FillPeerSpeakers(list, peerCapturedPath);
	}

	private void OnSpeakerChanged(object sender, EventArgs e)
	{
		if (!fillingSpeakers && cboPeerSpeaker.SelectedItem is SpeakerItem speakerItem && speakerItem.Path.Length != 0 && !string.Equals(speakerItem.Path, peerCapturedPath, StringComparison.OrdinalIgnoreCase))
		{
			peerCapturedPath = speakerItem.Path;
			cfg["peer_captured"] = peerCapturedPath;
			SaveConfig();
			if (chkUsePeerVoice.Checked && mainRunning)
			{
				StartVcInternal(showErrors: false);
			}
			UpdatePeerStatusLabel();
		}
	}

	private void UpdatePeerStatusLabel()
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (peerCapturedPath.Length > 0 && File.Exists(peerCapturedPath))
		{
			stringBuilder.Append("对方音色：").Append(Path.GetFileName(peerCapturedPath));
		}
		else
		{
			stringBuilder.Append("对方音色：未抓取");
		}
		if (!hotkeyRegistered && IsHandleCreated)
		{
			stringBuilder.Append(" · 热键 ").Append(HotkeyText()).Append(" 被占用");
		}
		if (peerRunning)
		{
			stringBuilder.Append(" · 对方→我 变声中（").Append(peerInferMs).Append(" ms/块）");
		}
		if (peerNote.Length > 0)
		{
			stringBuilder.Append(" · ").Append(peerNote);
		}
		string text = stringBuilder.ToString();
		if (lblPeerStatus.Text != text)
		{
			lblPeerStatus.Text = text;
		}
	}

	private void SaveConfig()
	{
		cfg["ref_path"] = txtRef.Text.Trim();
		if (!string.IsNullOrEmpty(calibPath))
		{
			cfg["calib_path"] = calibPath;
		}
		else
		{
			cfg.Remove("calib_path");
		}
		if (!string.IsNullOrEmpty(calibTargetPath))
		{
			cfg["calib_target"] = calibTargetPath;
		}
		else
		{
			cfg.Remove("calib_target");
		}
		if (!string.IsNullOrEmpty(loaderDir))
		{
			cfg["loader_dir"] = loaderDir;
		}
		else
		{
			cfg.Remove("loader_dir");
		}
		if (!string.IsNullOrEmpty(resolvedModelDir))
		{
			cfg["meanvc2_model_dir"] = resolvedModelDir;
		}
		if (!string.IsNullOrEmpty(resolvedUvrDir))
		{
			cfg["uvr_model_dir"] = resolvedUvrDir;
		}
		if (!string.IsNullOrEmpty(resolvedLoaderDir))
		{
			cfg["loader_dir"] = resolvedLoaderDir;
		}
		if (selectedSlotIdx >= 0)
		{
			cfg["loader_slot"] = selectedSlotIdx.ToString();
		}
		else
		{
			cfg.Remove("loader_slot");
		}
		cfg["input"] = ((cboInput.SelectedItem == null) ? "" : ((DeviceItem)cboInput.SelectedItem).Name);
		cfg["monitor"] = ((cboMonitor.SelectedItem == null) ? "" : ((DeviceItem)cboMonitor.SelectedItem).Name);
		cfg["cable"] = ((cboCable.SelectedItem == null) ? "" : ((DeviceItem)cboCable.SelectedItem).Name);
		cfg["monitor_on"] = (chkMonitor.Checked ? "true" : "false");
		cfg["cable_on"] = (chkCable.Checked ? "true" : "false");
		cfg["tau"] = ((double)tbTau.Value / 100.0).ToString("0.00");
		cfg["chunk_sec"] = nudChunk.Value.ToString("0.00", CultureInfo.InvariantCulture);
		cfg["overlap_sec"] = nudOverlap.Value.ToString("0.00");
		cfg["gain"] = nudGain.Value.ToString("0.00", CultureInfo.InvariantCulture);
		cfg["realtime_engine"] = ((SelVal(cboEngine).Length == 0) ? "dsp" : SelVal(cboEngine));
		cfg["vc_preset"] = ((SelVal(cboVcPreset).Length == 0) ? "120ms" : SelVal(cboVcPreset));
		cfg["peer_input"] = SelName(cboPeerIn);
		cfg["peer_output"] = SelName(cboPeerOut);
		cfg["peer_seconds"] = nudPeerSec.Value.ToString("0.0", CultureInfo.InvariantCulture);
		cfg["use_peer_voice"] = (chkUsePeerVoice.Checked ? "true" : "false");
		cfg["peer_convert"] = (chkPeerConvert.Checked ? "true" : "false");
		if (peerCapturedPath.Length > 0 && File.Exists(peerCapturedPath))
		{
			cfg["peer_captured"] = peerCapturedPath;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (object item in cboPeerSpeaker.Items)
		{
			if (item is SpeakerItem speakerItem && speakerItem.Path.Length != 0)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append("||");
				}
				stringBuilder.Append(speakerItem.Label).Append("|").Append(speakerItem.Path);
			}
		}
		cfg["peer_speakers"] = stringBuilder.ToString();
		MonSourceItem monSourceItem = cboMonSource.SelectedItem as MonSourceItem;
		cfg["monitor_source"] = ((monSourceItem != null) ? monSourceItem.Value : "raw");
		cfg["hk_mods"] = hkMods.ToString();
		cfg["hk_key"] = hkVk.ToString();
		cfg["theme"] = Themes.Cur.Name;
		Ini.Write(ConfigPath, cfg);
	}
}
public class JsonObj
{
	private readonly string raw;

	public JsonObj(string json)
	{
		raw = json ?? "";
	}

	public string Str(string key)
	{
		string value = "\"" + key + "\"";
		int num = raw.IndexOf(value, StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return "";
		}
		int num2 = raw.IndexOf(':', num);
		if (num2 < 0)
		{
			return "";
		}
		int num3 = raw.IndexOf('"', num2 + 1);
		if (num3 < 0)
		{
			return "";
		}
		int num4 = raw.IndexOf('"', num3 + 1);
		if (num4 < 0)
		{
			return "";
		}
		return raw.Substring(num3 + 1, num4 - num3 - 1).Replace("\\/", "/");
	}

	public float Float(string key)
	{
		string s = Num(key);
		if (!double.TryParse(s, out var result))
		{
			return 0f;
		}
		return (float)result;
	}

	public string NumText(string key)
	{
		string text = Num(key);
		if (text.Length != 0)
		{
			return text;
		}
		return "0";
	}

	public bool Bool(string key)
	{
		string value = "\"" + key + "\"";
		int num = raw.IndexOf(value, StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return false;
		}
		int num2 = raw.IndexOf(':', num);
		if (num2 < 0)
		{
			return false;
		}
		int i;
		for (i = num2 + 1; i < raw.Length && (raw[i] == ' ' || raw[i] == '\t'); i++)
		{
		}
		if (string.CompareOrdinal(raw, i, "true", 0, 4) == 0)
		{
			return true;
		}
		if (string.CompareOrdinal(raw, i, "false", 0, 5) == 0)
		{
			return false;
		}
		return Num(key) == "1";
	}

	private string Num(string key)
	{
		string value = "\"" + key + "\"";
		int num = raw.IndexOf(value, StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return "0";
		}
		int num2 = raw.IndexOf(':', num);
		if (num2 < 0)
		{
			return "0";
		}
		int i;
		for (i = num2 + 1; i < raw.Length && (raw[i] == ' ' || raw[i] == '\t'); i++)
		{
		}
		int j;
		for (j = i; j < raw.Length && (char.IsDigit(raw[j]) || raw[j] == '.' || raw[j] == '-' || raw[j] == 'e' || raw[j] == 'E'); j++)
		{
		}
		return raw.Substring(i, j - i);
	}

	private string RawField(string key)
	{
		string value = "\"" + key + "\"";
		int num = raw.IndexOf(value, StringComparison.OrdinalIgnoreCase);
		if (num < 0)
		{
			return "[]";
		}
		int num2 = raw.IndexOf(':', num);
		if (num2 < 0)
		{
			return "[]";
		}
		int num3 = raw.IndexOf('[', num2);
		if (num3 < 0)
		{
			return "[]";
		}
		int num4 = 0;
		for (int i = num3; i < raw.Length; i++)
		{
			if (raw[i] == '[')
			{
				num4++;
			}
			else if (raw[i] == ']')
			{
				num4--;
				if (num4 == 0)
				{
					return raw.Substring(num3, i - num3 + 1);
				}
			}
		}
		return "[]";
	}

	public List<JsonObj> List(string key)
	{
		List<JsonObj> list = new List<JsonObj>();
		string text = RawField(key);
		if (text.Length <= 2)
		{
			return list;
		}
		int num = 0;
		int num2 = -1;
		for (int i = 1; i < text.Length - 1; i++)
		{
			if (text[i] == '{')
			{
				if (num == 0)
				{
					num2 = i;
				}
				num++;
			}
			else if (text[i] == '}')
			{
				num--;
				if (num == 0)
				{
					list.Add(new JsonObj(text.Substring(num2, i - num2 + 1)));
				}
			}
		}
		return list;
	}
}
public static class Program
{
	[STAThread]
	public static void Main(string[] args)
	{
		if (args != null && args.Length >= 1 && args[0] == "--vc-rename")
		{
			Environment.Exit(VcRename.RunCli(args));
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.Run(new MainForm());
	}
}
