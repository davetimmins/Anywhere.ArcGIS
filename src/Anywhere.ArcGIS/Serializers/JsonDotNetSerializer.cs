namespace Anywhere.ArcGIS.Serializers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Common;
    using Anywhere.ArcGIS.Operation;

    public class JsonDotNetSerializer : ISerializer
    {
        static ISerializer _serializer = null;

        public static ISerializer Create(Newtonsoft.Json.JsonSerializerSettings settings = null)
        {
            if (_serializer == null)
            {
                _serializer = new JsonDotNetSerializer(settings);
            }
            return _serializer;
        }

        readonly Newtonsoft.Json.JsonSerializerSettings _settings;

        public JsonDotNetSerializer(Newtonsoft.Json.JsonSerializerSettings settings = null)
        {
            _settings = settings ?? new Newtonsoft.Json.JsonSerializerSettings
                {
                    NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore,
                    MissingMemberHandling = Newtonsoft.Json.MissingMemberHandling.Ignore,
                    StringEscapeHandling = Newtonsoft.Json.StringEscapeHandling.EscapeHtml,
                    TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None
                };
        }

        public Dictionary<string, string> AsDictionary<T>(T objectToConvert) where T : CommonParameters
        {
            if (objectToConvert == null)
            {
                throw new ArgumentNullException(nameof(objectToConvert));
            }

            // Build the token directly instead of serializing to a string and parsing it back.
            var serializer = CreateSerializer();
            var jobject = Newtonsoft.Json.Linq.JObject.FromObject(objectToConvert, serializer);

            var dict = new Dictionary<string, string>(jobject.Count);
            foreach (var property in jobject.Properties())
            {
                var value = property.Value;

                // NullValueHandling.Ignore normally drops these, but honour it explicitly in
                // case a caller supplies settings that keep null values.
                if (value.Type == Newtonsoft.Json.Linq.JTokenType.Null ||
                    value.Type == Newtonsoft.Json.Linq.JTokenType.Undefined)
                {
                    continue;
                }

                // A string is a form value in its own right, so use it unquoted. Everything
                // else (booleans, numbers, nested objects/arrays) is written as compact,
                // culture-invariant JSON so form values stay canonical and machine-friendly.
                dict.Add(
                    property.Name,
                    value.Type == Newtonsoft.Json.Linq.JTokenType.String
                        ? (string)value
                        : Newtonsoft.Json.JsonConvert.SerializeObject(value, Newtonsoft.Json.Formatting.None, _settings));
            }

            return dict;
        }

        public T AsPortalResponse<T>(string dataToConvert) where T : IPortalResponse
        {
            using (var textReader = new System.IO.StringReader(dataToConvert))
            using (var jsonReader = new Newtonsoft.Json.JsonTextReader(textReader))
            {
                return CreateSerializer().Deserialize<T>(jsonReader);
            }
        }

        Newtonsoft.Json.JsonSerializer CreateSerializer()
        {
            var serializer = Newtonsoft.Json.JsonSerializer.Create(_settings);
            if (!serializer.Converters.Any(converter => converter is GeometryJsonConverter))
            {
                serializer.Converters.Add(new GeometryJsonConverter());
            }

            return serializer;
        }
    }
}
