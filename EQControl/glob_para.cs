using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;

namespace EQControl;

internal class glob_para
{
	public static string[] fre_str = new string[31]
	{
		"20Hz", "25Hz", "31.5Hz", "40Hz", "50Hz", "63Hz", "80Hz", "100Hz", "125Hz", "150Hz",
		"200Hz", "250Hz", "315Hz", "400Hz", "500Hz", "630Hz", "800Hz", "1KHz", "1.25KHz", "1.6KHz",
		"2KHz", "2.5KHz", "3.15KHz", "4KHz", "5KHz", "6.3KHz", "8KHz", "10KHz", "12.5KHz", "16KHz",
		"20KHz"
	};

	public static List<Color> GetConstants(Type enumType)
	{
		MethodAttributes methodAttributes = MethodAttributes.Public | MethodAttributes.Static;
		PropertyInfo[] properties = enumType.GetProperties();
		List<Color> list = new List<Color>();
		foreach (PropertyInfo propertyInfo in properties)
		{
			if (propertyInfo.PropertyType == typeof(Color))
			{
				MethodInfo getMethod = propertyInfo.GetGetMethod();
				if (getMethod != null && (getMethod.Attributes & methodAttributes) == methodAttributes)
				{
					object[] index = null;
					list.Add((Color)propertyInfo.GetValue(null, index));
				}
			}
		}
		return list;
	}
}
