namespace ArcGIS.Test
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Common;
    using Anywhere.ArcGIS.Operation;
    using Anywhere.ArcGIS.Serializers;
    using Xunit;

    public class SerializerTests
    {
        const string RelativeUrl = "rest/services/Example/MapServer/0";

        [Fact]
        public void FactoryReturnsJsonDotNetSerializerByDefault()
        {
            Assert.IsType<JsonDotNetSerializer>(SerializerFactory.Get());
        }

        [Fact]
        public void AsDictionaryIncludesPopulatedProperties()
        {
            var serializer = new JsonDotNetSerializer();
            var dictionary = serializer.AsDictionary(new Query(RelativeUrl));

            Assert.Equal("json", dictionary["f"]);
            Assert.Equal("1=1", dictionary["where"]);
            Assert.Equal("*", dictionary["outFields"]);
            Assert.Equal(GeometryTypes.Envelope, dictionary["geometryType"]);
            Assert.Equal(SpatialRelationshipTypes.Intersects, dictionary["spatialRel"]);
            Assert.Equal("true", dictionary["returnGeometry"]);
        }

        [Fact]
        public void AsDictionaryOmitsNullProperties()
        {
            var serializer = new JsonDotNetSerializer();
            var dictionary = serializer.AsDictionary(new Query(RelativeUrl));

            Assert.False(dictionary.ContainsKey("token"));
            Assert.False(dictionary.ContainsKey("geometry"));
            Assert.False(dictionary.ContainsKey("objectIds"));
            Assert.False(dictionary.ContainsKey("time"));
            Assert.False(dictionary.ContainsKey("inSR"));
        }

        [Fact]
        public void AsDictionaryIncludesTokenAndJoinedCollectionsWhenSet()
        {
            var serializer = new JsonDotNetSerializer();
            var query = new Query(RelativeUrl)
            {
                Token = "a-token",
                ObjectIds = new List<long> { 1, 2 },
                OutFields = new List<string> { "OBJECTID", "NAME" }
            };

            var dictionary = serializer.AsDictionary(query);

            Assert.Equal("a-token", dictionary["token"]);
            Assert.Equal("1,2", dictionary["objectIds"]);
            Assert.Equal("OBJECTID,NAME", dictionary["outFields"]);
        }

        [Fact]
        public void AsDictionaryFlattensNestedGeometryToAString()
        {
            var serializer = new JsonDotNetSerializer();
            var query = new Query(RelativeUrl)
            {
                Geometry = new Point { X = 1.5, Y = -2.5, SpatialReference = SpatialReference.WGS84 }
            };

            var dictionary = serializer.AsDictionary(query);

            Assert.True(dictionary.ContainsKey("geometry"));
            Assert.Contains("1.5", dictionary["geometry"]);
            Assert.Contains("-2.5", dictionary["geometry"]);
        }

        [Fact]
        public void AsDictionaryEmitsInvariantNumbersRegardlessOfCulture()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                var serializer = new JsonDotNetSerializer();
                var query = new Query(RelativeUrl) { Distance = 1.5 };

                var dictionary = serializer.AsDictionary(query);

                Assert.Equal("1.5", dictionary["distance"]);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void AsDictionaryWritesNestedStructuresAsCompactJson()
        {
            var serializer = new JsonDotNetSerializer();
            var query = new Query(RelativeUrl)
            {
                Geometry = new Point { X = 1.5, Y = -2.5, SpatialReference = SpatialReference.WGS84 },
                OutputStatistics = new List<OutputStatistic>
                {
                    new OutputStatistic { StatisticType = StatisticTypes.Count, OnField = "OBJECTID", OutField = "cnt" }
                }
            };

            var dictionary = serializer.AsDictionary(query);

            Assert.DoesNotContain("\n", dictionary["geometry"]);
            Assert.DoesNotContain("\r", dictionary["geometry"]);
            Assert.DoesNotContain("\n", dictionary["outStatistics"]);
            Assert.Contains("\"statisticType\":\"count\"", dictionary["outStatistics"]);
        }

        [Fact]
        public void AsDictionaryRejectsNull()
        {
            var serializer = new JsonDotNetSerializer();

            Assert.Throws<ArgumentNullException>(() => serializer.AsDictionary<Query>(null));
        }

        [Fact]
        public void CanDeserialiseObjectIdsResponse()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryForIdsResponse>(
                "{\"objectIdFieldName\":\"OBJECTID\",\"objectIds\":[1,2,3]}");

            Assert.Equal("OBJECTID", response.ObjectIdFieldName);
            Assert.Equal(new long[] { 1, 2, 3 }, response.ObjectIds);
        }

        [Fact]
        public void CanDeserialiseExtentResponse()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryForExtentResponse>(
                "{\"count\":5,\"extent\":{\"xmin\":1,\"ymin\":2,\"xmax\":3,\"ymax\":4,\"spatialReference\":{\"wkid\":4326}}}");

            Assert.Equal(5, response.NumberOfResults);
            Assert.NotNull(response.Extent);
            Assert.Equal(1.0, response.Extent.XMin);
            Assert.Equal(2.0, response.Extent.YMin);
            Assert.Equal(3.0, response.Extent.XMax);
            Assert.Equal(4.0, response.Extent.YMax);
            Assert.Equal(4326, response.Extent.SpatialReference.Wkid.GetValueOrDefault());
        }

        [Fact]
        public void CanDeserialiseFeaturesWithGeometryAndAttributes()
        {
            var serializer = new JsonDotNetSerializer();
            const string json = @"{
                ""geometryType"": ""esriGeometryPoint"",
                ""features"": [
                    {
                        ""geometry"": { ""x"": 1.5, ""y"": -2.5, ""spatialReference"": { ""wkid"": 4326 } },
                        ""attributes"": { ""objectid"": 7, ""name"": ""abc"" }
                    }
                ]
            }";

            var response = serializer.AsPortalResponse<QueryResponse<Point>>(json);

            var feature = Assert.Single(response.Features);
            Assert.NotNull(feature.Geometry);
            Assert.Equal(1.5, feature.Geometry.X);
            Assert.Equal(-2.5, feature.Geometry.Y);
            Assert.Equal(4326, feature.Geometry.SpatialReference.Wkid.GetValueOrDefault());
            Assert.Equal("abc", feature.AttributeValue("name"));
            Assert.Equal(7L, feature.ObjectID);
            Assert.Equal(typeof(Point), response.GeometryType);
        }

        [Theory]
        [InlineData("esriGeometryPoint", "{\"x\":1.5,\"y\":-2.5}", typeof(Point))]
        [InlineData("esriGeometryMultipoint", "{\"points\":[[1,2],[3,4]]}", typeof(MultiPoint))]
        [InlineData("esriGeometryPolyline", "{\"paths\":[[[1,2],[3,4]]]}", typeof(Polyline))]
        [InlineData("esriGeometryPolygon", "{\"rings\":[[[1,2],[3,4],[1,2]]]}", typeof(Polygon))]
        [InlineData("esriGeometryEnvelope", "{\"xmin\":1,\"ymin\":2,\"xmax\":3,\"ymax\":4}", typeof(Extent))]
        public void CanDeserialiseFeaturesWithInferredGeometryType(string geometryType, string geometry, Type expectedType)
        {
            var serializer = new JsonDotNetSerializer();
            var json = $"{{\"geometryType\":\"{geometryType}\",\"features\":[{{\"geometry\":{geometry}}}]}}";

            var response = serializer.AsPortalResponse<QueryResponse<IGeometry>>(json);

            Assert.Equal(expectedType, Assert.Single(response.Features).Geometry.GetType());
            Assert.Equal(expectedType, response.GeometryType);
        }

        [Fact]
        public void GeometryTypeIsInferredFromDeserialisedGeometryWhenNotProvided()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryResponse<IGeometry>>(
                "{\"features\":[{\"geometry\":{\"xmin\":1,\"ymin\":2,\"xmax\":3,\"ymax\":4}}]}");

            Assert.Equal(typeof(Extent), response.GeometryType);
        }

        [Fact]
        public void CannotDeserialiseUnsupportedGeometryShapeAsIGeometry()
        {
            var serializer = new JsonDotNetSerializer();

            Assert.Throws<Newtonsoft.Json.JsonSerializationException>(() =>
                serializer.AsPortalResponse<QueryResponse<IGeometry>>(
                    "{\"features\":[{\"geometry\":{\"unsupported\":true}}]}"));
        }

        [Fact]
        public void CanDeserialiseErrorResponse()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryForCountResponse>(
                "{\"error\":{\"code\":498,\"message\":\"Invalid token.\",\"details\":[\"a\",\"b\"],\"description\":\"desc\"}}");

            Assert.NotNull(response.Error);
            Assert.Equal(498, response.Error.Code);
            Assert.Equal("Invalid token.", response.Error.Message);
            Assert.Equal(new[] { "a", "b" }, response.Error.Details);
        }

        [Fact]
        public void UnknownMembersAreIgnored()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryForCountResponse>(
                "{\"count\":2,\"unknown\":\"ignored\",\"nested\":{\"a\":1}}");

            Assert.Equal(2, response.NumberOfResults);
        }

        [Fact]
        public void EmptyFeatureCollectionDeserialisesToEmptyFeatures()
        {
            var serializer = new JsonDotNetSerializer();

            var response = serializer.AsPortalResponse<QueryResponse<Point>>(
                "{\"geometryType\":\"esriGeometryPoint\",\"features\":[]}");

            Assert.Empty(response.Features ?? Enumerable.Empty<Feature<Point>>());
        }
    }
}
