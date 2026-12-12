using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImHuman.Online
{
    // JsonUtility handles the fixed contract. This reader handles only dynamic translation keys.
    internal static class ShipWireJson
    {
        internal static WireMessage Decode(string json)
        {
            var message = JsonUtility.FromJson<WireMessage>(json);
            // Unity may materialize a JSON null/missing array as an empty array.
            // Only a populated own ballot represents a submitted vote.
            if (message?.payload?.match?.ownVotes?.Length == 0)
                message.payload.match.ownVotes = null;
            var text = message?.payload?.translation?.text;
            if (text == null) return message;
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            int position = 0;
            ReadValue(json, ref position, "", values);
            text.answers = values;
            return message;
        }

        private static void SkipSpace(string json, ref int position)
        {
            while (position < json.Length && char.IsWhiteSpace(json[position])) position++;
        }

        private static string ReadString(string json, ref int position)
        {
            int start = position++;
            while (position < json.Length)
            {
                char current = json[position++];
                if (current == (char)92) position++;
                else if (current == '"')
                    return JsonUtility.FromJson<StringValue>("{" + (char)34 + "value" + (char)34 + ":" + json.Substring(start, position - start) + "}").value;
            }
            throw new ArgumentException("Incomplete JSON string");
        }

        private static void ReadValue(string json, ref int position, string path, Dictionary<string, string> answers)
        {
            SkipSpace(json, ref position);
            if (position >= json.Length) throw new ArgumentException("Incomplete JSON value");
            char type = json[position];
            if (type == '{' || type == '[')
            {
                position++;
                SkipSpace(json, ref position);
                char end = type == '{' ? '}' : ']';
                while (position < json.Length && json[position] != end)
                {
                    string nextPath = path;
                    if (type == '{')
                    {
                        string key = ReadString(json, ref position);
                        SkipSpace(json, ref position);
                        if (json[position++] != ':') throw new ArgumentException("Invalid JSON property");
                        nextPath = path + "/" + key;
                    }
                    ReadValue(json, ref position, nextPath, answers);
                    SkipSpace(json, ref position);
                    if (position < json.Length && json[position] == ',') { position++; SkipSpace(json, ref position); }
                    else break;
                }
                if (position >= json.Length || json[position++] != end) throw new ArgumentException("Incomplete JSON container");
            }
            else if (type == '"')
            {
                string value = ReadString(json, ref position);
                const string prefix = "/payload/translation/text/answer.";
                if (path.StartsWith(prefix, StringComparison.Ordinal)) answers[path.Substring(prefix.Length)] = value;
            }
            else
            {
                while (position < json.Length && json[position] != ',' && json[position] != '}' && json[position] != ']')
                    position++;
            }
        }

        [Serializable] private sealed class StringValue { public string value; }
    }
}
