namespace ArcGIS.Test
{
    using System;
    using System.Collections.Generic;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Common;
    using Anywhere.ArcGIS.Operation;
    using Xunit;

    public class QueryTests
    {
        const string RelativeUrl = "rest/services/Example/MapServer/0";

        [Fact]
        public void QueryHasExpectedDefaults()
        {
            var query = new Query(RelativeUrl);

            Assert.Equal("1=1", query.Where);
            Assert.True(query.ReturnGeometry);
            Assert.Equal(SpatialRelationshipTypes.Intersects, query.SpatialRelationship);
            Assert.Equal("*", query.OutFieldsValue);
            Assert.Null(query.ObjectIdsValue);
            Assert.Null(query.OrderByValue);
            Assert.Equal(string.Empty, query.GroupByFieldsValue);
            Assert.Null(query.InputSpatialReference);
            Assert.Null(query.Time);
            Assert.Null(query.Geometry);
        }

        [Fact]
        public void QueryTargetsTheQueryOperation()
        {
            var query = new Query(RelativeUrl);

            Assert.Equal(RelativeUrl + "/query", query.RelativeUrl);
        }

        [Fact]
        public void GeometryTypeDefaultsToEnvelopeWhenNoGeometryIsSet()
        {
            var query = new Query(RelativeUrl);

            Assert.Equal(GeometryTypes.Envelope, query.GeometryType);
        }

        [Theory]
        [InlineData(typeof(Point), "esriGeometryPoint")]
        [InlineData(typeof(MultiPoint), "esriGeometryMultipoint")]
        [InlineData(typeof(Polyline), "esriGeometryPolyline")]
        [InlineData(typeof(Polygon), "esriGeometryPolygon")]
        [InlineData(typeof(Extent), "esriGeometryEnvelope")]
        public void GeometryTypeReflectsTheInputGeometry(Type geometryType, string expected)
        {
            Assert.Equal(expected, GeometryTypes.ToTypeName(geometryType));
        }

        [Fact]
        public void GeometryTypeReflectsTheAssignedGeometry()
        {
            var query = new Query(RelativeUrl) { Geometry = new Point { X = 1, Y = 2 } };

            Assert.Equal(GeometryTypes.Point, query.GeometryType);
        }

        [Fact]
        public void UnknownGeometryTypeNameFallsBackToEnvelope()
        {
            Assert.Equal(GeometryTypes.Envelope, GeometryTypes.ToTypeName(typeof(object)));
        }

        [Fact]
        public void GeometryTypeNameCanBeResolvedBackToAType()
        {
            Assert.Equal(typeof(Point), GeometryTypes.ToType(GeometryTypes.Point));
            Assert.Equal(typeof(Polygon), GeometryTypes.ToType(GeometryTypes.Polygon));
            Assert.Null(GeometryTypes.ToType("not-a-geometry"));
            Assert.Null(GeometryTypes.ToType(null));
        }

        [Fact]
        public void InputSpatialReferenceComesFromTheGeometry()
        {
            var geometry = new Point { X = 1, Y = 2, SpatialReference = SpatialReference.WGS84 };
            var query = new Query(RelativeUrl) { Geometry = geometry };

            Assert.Same(SpatialReference.WGS84, query.InputSpatialReference);
        }

        [Fact]
        public void OutFieldsValueJoinsFieldsWithCommas()
        {
            var query = new Query(RelativeUrl) { OutFields = new List<string> { "OBJECTID", "NAME" } };

            Assert.Equal("OBJECTID,NAME", query.OutFieldsValue);
        }

        [Fact]
        public void OutFieldsValueIsWildcardWhenEmpty()
        {
            var query = new Query(RelativeUrl) { OutFields = new List<string>() };

            Assert.Equal("*", query.OutFieldsValue);
        }

        [Fact]
        public void ObjectIdsValueIsNullWhenEmptyAndJoinedWhenSet()
        {
            var query = new Query(RelativeUrl);

            Assert.Null(query.ObjectIdsValue);

            query.ObjectIds = new List<long> { 1, 2, 3 };

            Assert.Equal("1,2,3", query.ObjectIdsValue);
        }

        [Fact]
        public void OrderByValueIsNullWhenEmptyAndJoinedWhenSet()
        {
            var query = new Query(RelativeUrl);

            Assert.Null(query.OrderByValue);

            query.OrderBy = new List<string> { "NAME ASC", "OBJECTID DESC" };

            Assert.Equal("NAME ASC,OBJECTID DESC", query.OrderByValue);
        }

        [Fact]
        public void GroupByFieldsValueIsEmptyWhenUnsetAndJoinedWhenSet()
        {
            var query = new Query(RelativeUrl);

            Assert.Equal(string.Empty, query.GroupByFieldsValue);

            query.GroupByFields = new List<string> { "A", "B" };

            Assert.Equal("A,B", query.GroupByFieldsValue);
        }

        [Fact]
        public void TimeIsNullWhenFromIsNotSet()
        {
            var query = new Query(RelativeUrl);

            Assert.Null(query.Time);
        }

        [Fact]
        public void TimeUsesFromForBothEndsWhenToIsNotSet()
        {
            var from = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var query = new Query(RelativeUrl) { From = from };

            Assert.Equal($"{from.ToUnixTime()},{from.ToUnixTime()}", query.Time);
        }

        [Fact]
        public void TimeUsesFromAndToWhenBothAreSet()
        {
            var from = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var to = new DateTime(2020, 1, 2, 12, 30, 0, DateTimeKind.Utc);
            var query = new Query(RelativeUrl) { From = from, To = to };

            Assert.Equal($"{from.ToUnixTime()},{to.ToUnixTime()}", query.Time);
        }

        [Fact]
        public void QueryForIdsDisablesGeometryAndRequestsIdsOnly()
        {
            var query = new QueryForIds(RelativeUrl);

            Assert.False(query.ReturnGeometry);
            Assert.True(query.ReturnIdsOnly);
        }

        [Fact]
        public void QueryForCountDisablesGeometryAndRequestsCountOnly()
        {
            var query = new QueryForCount(RelativeUrl);

            Assert.False(query.ReturnGeometry);
            Assert.True(query.ReturnCountOnly);
        }
    }
}
