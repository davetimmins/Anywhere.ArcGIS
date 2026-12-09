namespace ArcGIS.Test
{
    using System;
    using Anywhere.ArcGIS.Common;
    using Anywhere.ArcGIS.Operation;
    using Xunit;

    public class EdgeCaseTests
    {
        [Fact]
        public void ArcGISErrorFormatsItself()
        {
            var error = new ArcGISError
            {
                Code = 400,
                Message = "Bad",
                Description = "desc",
                Details = new[] { "a", "b" }
            };

            Assert.Equal("Code 400: Bad. desc\na b", error.ToString());
        }

        [Fact]
        public void LinkDefaultsToSelfGet()
        {
            var link = new Link("http://example.test/resource");

            Assert.Equal("http://example.test/resource", link.Href);
            Assert.Equal("self", link.Relation);
            Assert.Equal("GET", link.Method);
            Assert.Null(link.Data);
        }

        [Fact]
        public void LinkWithDataDefaultsToPost()
        {
            var data = new Query("rest/services/Example/MapServer/0");

            var link = new Link("http://example.test/resource", data);

            Assert.Equal("POST", link.Method);
            Assert.Equal("self", link.Relation);
            Assert.Same(data, link.Data);
        }

        [Fact]
        public void LinkAcceptsACustomRelation()
        {
            var link = new Link("http://example.test/resource", "related");

            Assert.Equal("related", link.Relation);
            Assert.Equal("GET", link.Method);
        }

        [Fact]
        public void SettingWktClearsAllWkidVariants()
        {
            var spatialReference = new SpatialReference
            {
                Wkid = 1,
                LatestWkid = 2,
                VCSWkid = 3,
                LatestVCSWkid = 4
            };

            spatialReference.Wkt = "GEOGCS[\"WGS 84\"]";

            Assert.Equal("GEOGCS[\"WGS 84\"]", spatialReference.Wkt);
            Assert.Null(spatialReference.Wkid);
            Assert.Null(spatialReference.LatestWkid);
            Assert.Null(spatialReference.VCSWkid);
            Assert.Null(spatialReference.LatestVCSWkid);
        }

        [Fact]
        public void WktEqualityIsCaseInsensitive()
        {
            var upper = new SpatialReference { Wkt = "GEOGCS[\"WGS 84\"]" };
            var lower = new SpatialReference { Wkt = "geogcs[\"wgs 84\"]" };

            Assert.Equal(upper, lower);
        }

        [Fact]
        public void WktSpatialReferenceDoesNotMatchAWkidOnlySpatialReference()
        {
            var wkt = new SpatialReference { Wkt = "GEOGCS[\"WGS 84\"]" };
            var wkid = new SpatialReference { Wkid = 4326 };

            Assert.NotEqual(wkt, wkid);
        }

        [Fact]
        public void SpatialReferencesWithDifferentWkidsAreNotEqual()
        {
            var first = new SpatialReference { Wkid = 4326 };
            var second = new SpatialReference { Wkid = 3857 };

            Assert.NotEqual(first, second);
        }

        [Fact]
        public void SpatialReferenceMatchesByItsLatestWkid()
        {
            var legacy = new SpatialReference { Wkid = 102100, LatestWkid = 3857 };
            var latestOnly = new SpatialReference { Wkid = 3857 };

            Assert.Equal(legacy, latestOnly);
        }

        [Fact]
        public void EqualSpatialReferencesHaveEqualHashCodes()
        {
            var plain = new SpatialReference { Wkid = 4326 };
            var withLatest = new SpatialReference { Wkid = 4326, LatestWkid = 4326 };

            Assert.Equal(plain, withLatest);
            Assert.Equal(plain.GetHashCode(), withLatest.GetHashCode());
        }

        [Fact]
        public void CaseInsensitiveWktSpatialReferencesHaveEqualHashCodes()
        {
            var upper = new SpatialReference { Wkt = "GEOGCS[\"WGS 84\"]" };
            var lower = new SpatialReference { Wkt = "geogcs[\"wgs 84\"]" };

            Assert.Equal(upper, lower);
            Assert.Equal(upper.GetHashCode(), lower.GetHashCode());
        }

        [Fact]
        public void FeatureCopyConstructorDeepCopiesAttributesAndGeometry()
        {
            var original = new Feature<Point>
            {
                Geometry = new Point { X = 1.0, Y = 2.0, SpatialReference = new SpatialReference { Wkid = 4326 } }
            };
            original.Attributes.Add("name", "original");

            var copy = new Feature<Point>(original, "id");

            Assert.NotSame(original.Attributes, copy.Attributes);
            Assert.NotSame(original.Geometry, copy.Geometry);
            Assert.True(original.AttributesAreTheSame(copy));

            copy.Attributes["name"] = "copy";
            copy.Geometry.X = 99;

            Assert.Equal("original", original.Attributes["name"]);
            Assert.Equal(1.0, original.Geometry.X);
        }

        [Fact]
        public void FeatureCopyConstructorRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new Feature<Point>((Feature<Point>)null, "id"));
        }

        [Fact]
        public void ObjectIdIsCachedAfterFirstResolution()
        {
            var feature = new Feature<Point>();
            feature.Attributes.Add("objectid", 5L);

            Assert.Equal(5L, feature.ObjectID);

            feature.Attributes["objectid"] = 9L;

            Assert.Equal(5L, feature.ObjectID);
        }

        [Fact]
        public void AttributeValueReturnsNullWithoutAttributes()
        {
            var feature = new Feature<Point>();

            Assert.Null(feature.AttributeValue("anything"));
            Assert.Null(feature.AttributeValue(null));
            Assert.Null(feature.AttributeValue("   "));

            feature.Attributes = null;

            Assert.Null(feature.AttributeValue("anything"));
        }

        [Fact]
        public void AttributeValueIsCaseInsensitive()
        {
            var feature = new Feature<Point>();
            feature.Attributes.Add("NAME", "value");

            Assert.Equal("value", feature.AttributeValue("name"));
            Assert.Equal("value", feature.AttributeValue("Name"));
        }
    }
}
