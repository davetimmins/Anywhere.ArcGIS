using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Anywhere.ArcGIS.Common
{
    public sealed class GeometryJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(IGeometry);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            var geometry = JObject.Load(reader);
            var geometryType = GetGeometryType(geometry);
            if (geometryType == null)
            {
                throw new JsonSerializationException("The geometry JSON does not match a supported ArcGIS geometry type.");
            }

            return geometry.ToObject(geometryType, serializer);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            serializer.Serialize(writer, value, value.GetType());
        }

        static Type GetGeometryType(JObject geometry)
        {
            if (HasProperties(geometry, "x", "y"))
            {
                return typeof(Point);
            }

            if (HasProperties(geometry, "points"))
            {
                return typeof(MultiPoint);
            }

            if (HasProperties(geometry, "paths"))
            {
                return typeof(Polyline);
            }

            if (HasProperties(geometry, "rings"))
            {
                return typeof(Polygon);
            }

            if (HasProperties(geometry, "xmin", "ymin", "xmax", "ymax"))
            {
                return typeof(Extent);
            }

            return null;
        }

        static bool HasProperties(JObject value, params string[] names)
        {
            foreach (var name in names)
            {
                if (value.Property(name, StringComparison.OrdinalIgnoreCase) == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
