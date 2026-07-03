using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Neopens.FrameworkLite.Logging
{
    /// <summary>
    /// 消息模板解析器
    /// </summary>
    internal static class TemplateParser
    {
        private static readonly Regex _templateRegex = new Regex(
            @"\{((?<format>@?)(?<name>[^:}]+))(:(?<alignment>[-]?\d+))?(:(?<formatString>[^}]+))?\}",
            RegexOptions.Compiled | RegexOptions.Singleline
        );

        /// <summary>
        /// 解析模板，提取参数名并填充属性
        /// </summary>
        /// <returns>格式化后的消息文本</returns>
        public static string ParseAndFill(string template, object[] args, Dictionary<string, object> properties)
        {
            if (string.IsNullOrEmpty(template) || args == null || args.Length == 0)
            {
                return template ?? string.Empty;
            }

            var matches = _templateRegex.Matches(template);
            var result = new StringBuilder(template);
            var offset = 0;

            int argIndex = 0;
            for (int i = 0; i < matches.Count && argIndex < args.Length; i++)
            {
                var match = matches[i];
                var name = match.Groups["name"].Value;
                var isObject = match.Groups["format"].Value == "@";
                var alignment = match.Groups["alignment"].Success ? int.Parse(match.Groups["alignment"].Value) : 0;
                var formatString = match.Groups["formatString"].Success ? match.Groups["formatString"].Value : null;

                var value = args[argIndex++];

                // 存储到属性字典
                properties[name] = value;

                // 如果是 {@Object} 或对象类型，深度序列化
                string displayValue = string.Empty;
                if (isObject || (value != null && !IsSimpleType(value.GetType())))
                {
                    //displayValue = JsonSerializer.Serialize(value);
                }
                else
                {
                    displayValue = FormatValue(value, formatString);
                }

                // 处理对齐
                if (alignment != 0)
                {
                    displayValue = alignment > 0
                        ? displayValue.PadLeft(alignment)
                        : displayValue.PadRight(Math.Abs(alignment));
                }

                // 替换占位符（注意偏移修正）
                var startIndex = match.Index + offset;
                result.Remove(startIndex, match.Length);
                result.Insert(startIndex, displayValue);
                offset += displayValue.Length - match.Length;
            }

            return result.ToString();
        }

        private static bool IsSimpleType(Type type)
        {
            return type.IsPrimitive ||
                   type == typeof(string) ||
                   type == typeof(decimal) ||
                   type == typeof(DateTime) ||
                   type == typeof(DateTimeOffset) ||
                   type == typeof(TimeSpan) ||
                   type == typeof(Guid) ||
                   type == typeof(Uri) ||
                   type.IsEnum ||
                   Nullable.GetUnderlyingType(type) != null && IsSimpleType(Nullable.GetUnderlyingType(type));
        }

        private static string FormatValue(object value, string formatString)
        {
            if (value == null) return "null";

            if (!string.IsNullOrEmpty(formatString) && value is IFormattable formattable)
            {
                return formattable.ToString(formatString, System.Globalization.CultureInfo.InvariantCulture);
            }

            return value.ToString();
        }

        /// <summary>
        /// 提取模板中的所有属性名
        /// </summary>
        public static List<string> ExtractPropertyNames(string template)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(template)) return names;

            var matches = _templateRegex.Matches(template);
            foreach (Match match in matches)
            {
                names.Add(match.Groups["name"].Value);
            }
            return names;
        }
    }
}
