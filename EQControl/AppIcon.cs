using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace EQControl;

/// <summary>
/// Carica l'icona applicativa incorporata nell'assembly. A differenza di
/// <see cref="Icon.ExtractAssociatedIcon(string)"/>, funziona anche quando
/// l'eseguibile viene avviato da un percorso UNC (share di rete), dove
/// l'estrazione dall'EXE non è supportata.
/// </summary>
internal static class AppIcon
{
	private const string ResourceName = "HidaEQ.AppIcon.ico";

	private static Icon cached;

	private static bool loaded;

	public static Icon Get()
	{
		if (!loaded)
		{
			loaded = true;
			cached = LoadEmbedded();
			if (cached == null)
			{
				cached = LoadFromExecutable();
			}
		}
		return cached;
	}

	public static void Apply(Form form)
	{
		if (form == null)
		{
			return;
		}
		Icon icon = Get();
		if (icon != null)
		{
			form.Icon = icon;
		}
	}

	private static Icon LoadEmbedded()
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
			if (stream == null)
			{
				return null;
			}
			return new Icon(stream);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static Icon LoadFromExecutable()
	{
		try
		{
			string path = Application.ExecutablePath;
			if (string.IsNullOrEmpty(path))
			{
				return null;
			}
			return Icon.ExtractAssociatedIcon(path);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
