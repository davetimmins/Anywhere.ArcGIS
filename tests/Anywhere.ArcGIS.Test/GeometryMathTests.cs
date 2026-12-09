namespace ArcGIS.Test
{
    using System;
    using Anywhere.ArcGIS;
    using Anywhere.ArcGIS.Common;
    using Anywhere.ArcGIS.GeoJson;
    using Xunit;

    public class GeometryMathTests
    {
        [Fact]
        public void PointCollectionExtentCoversAllCoordinates()
        {
            var points = new PointCollection
            {
                new[] { 1.0, 2.0 },
                new[] { 3.0, -4.0 },
                new[] { -1.0, 5.0 }
            };

            var extent = points.CalculateExtent(SpatialReference.WGS84);

            Assert.Equal(-1.0, extent.XMin);
            Assert.Equal(-4.0, extent.YMin);
            Assert.Equal(3.0, extent.XMax);
            Assert.Equal(5.0, extent.YMax);
            Assert.Same(SpatialReference.WGS84, extent.SpatialReference);
        }

        [Fact]
        public void PointCollectionExtentIsNullWhenEmpty()
        {
            Assert.Null(new PointCollection().CalculateExtent(null));
        }

        [Fact]
        public void PointCollectionExtentIgnoresNullEntries()
        {
            var points = new PointCollection
            {
                null,
                new[] { 2.0, 3.0 },
                null
            };

            var extent = points.CalculateExtent(null);

            Assert.NotNull(extent);
            Assert.Equal(2.0, extent.XMin);
            Assert.Equal(3.0, extent.YMin);
            Assert.Equal(2.0, extent.XMax);
            Assert.Equal(3.0, extent.YMax);
        }

        [Fact]
        public void PointCollectionPointsMapsZAndMDimensions()
        {
            var points = new PointCollection
            {
                new[] { 1.0, 2.0 },
                new[] { 3.0, 4.0, 5.0 },
                new[] { 6.0, 7.0, 8.0, 9.0 }
            };

            var mapped = points.Points;

            Assert.Equal(3, mapped.Count);

            Assert.Null(mapped[0].Z);
            Assert.Null(mapped[0].M);

            Assert.True(mapped[1].Z.HasValue);
            Assert.Equal(5.0, mapped[1].Z.Value);
            Assert.Null(mapped[1].M);

            Assert.True(mapped[2].Z.HasValue);
            Assert.Equal(8.0, mapped[2].Z.Value);
            Assert.True(mapped[2].M.HasValue);
            Assert.Equal(9.0, mapped[2].M.Value);
        }

        [Fact]
        public void PointCollectionPointsFiltersShortAndNullEntries()
        {
            var points = new PointCollection
            {
                new[] { 10.0 },
                null,
                new[] { 1.0, 2.0 }
            };

            var mapped = points.Points;

            var point = Assert.Single(mapped);
            Assert.Equal(1.0, point.X);
            Assert.Equal(2.0, point.Y);
        }

        [Fact]
        public void PointCollectionCloneIsIndependent()
        {
            var original = new PointCollection { new[] { 1.0, 2.0 } };

            var clone = original.Clone();
            clone[0][0] = 99;

            Assert.NotSame(original[0], clone[0]);
            Assert.Equal(1.0, original[0][0]);
            Assert.Equal(99.0, clone[0][0]);
        }

        [Fact]
        public void PolylineExtentSpansAllPaths()
        {
            var polyline = new Polyline
            {
                SpatialReference = SpatialReference.WGS84,
                Paths = new PointCollectionList
                {
                    new PointCollection { new[] { 0.0, 0.0 }, new[] { 1.0, 1.0 } },
                    new PointCollection { new[] { 5.0, -2.0 }, new[] { 3.0, 4.0 } }
                }
            };

            var extent = polyline.GetExtent();

            Assert.NotNull(extent);
            Assert.Equal(0.0, extent.XMin);
            Assert.Equal(-2.0, extent.YMin);
            Assert.Equal(5.0, extent.XMax);
            Assert.Equal(4.0, extent.YMax);
            Assert.Same(SpatialReference.WGS84, extent.SpatialReference);
        }

        [Fact]
        public void PolylineExtentIsNullWithoutPaths()
        {
            var polyline = new Polyline { Paths = new PointCollectionList() };

            Assert.Null(polyline.GetExtent());
        }

        [Fact]
        public void PolygonExtentSpansAllRings()
        {
            var polygon = new Polygon
            {
                SpatialReference = SpatialReference.WGS84,
                Rings = new PointCollectionList
                {
                    new PointCollection { new[] { 0.0, 0.0 }, new[] { 1.0, 0.0 }, new[] { 1.0, 1.0 } },
                    new PointCollection { new[] { -3.0, -2.0 }, new[] { 2.0, 2.0 } }
                }
            };

            var extent = polygon.GetExtent();

            Assert.NotNull(extent);
            Assert.Equal(-3.0, extent.XMin);
            Assert.Equal(-2.0, extent.YMin);
            Assert.Equal(2.0, extent.XMax);
            Assert.Equal(2.0, extent.YMax);
            Assert.Same(SpatialReference.WGS84, extent.SpatialReference);
        }

        [Fact]
        public void MultiPointExtentCoversAllPoints()
        {
            var multiPoint = new MultiPoint
            {
                SpatialReference = SpatialReference.WGS84,
                Points = new PointCollection { new[] { 1.0, 2.0 }, new[] { 3.0, 4.0 } }
            };

            var extent = multiPoint.GetExtent();

            Assert.Equal(1.0, extent.XMin);
            Assert.Equal(2.0, extent.YMin);
            Assert.Equal(3.0, extent.XMax);
            Assert.Equal(4.0, extent.YMax);
            Assert.Same(SpatialReference.WGS84, extent.SpatialReference);
        }

        [Fact]
        public void ExtentCentreIsTheMidpoint()
        {
            var extent = new Extent
            {
                XMin = 0.0,
                YMin = 0.0,
                XMax = 10.0,
                YMax = 20.0,
                SpatialReference = SpatialReference.WGS84
            };

            var centre = extent.GetCenter();

            Assert.Equal(5.0, centre.X);
            Assert.Equal(10.0, centre.Y);
            Assert.Same(SpatialReference.WGS84, centre.SpatialReference);
        }

        [Fact]
        public void ExtentUnionMergesRanges()
        {
            var first = new Extent { XMin = 0.0, YMin = 0.0, XMax = 1.0, YMax = 1.0, SpatialReference = SpatialReference.WGS84 };
            var second = new Extent { XMin = -1.0, YMin = 2.0, XMax = 5.0, YMax = 3.0, SpatialReference = SpatialReference.WGS84 };

            var union = first.Union(second);

            Assert.Equal(-1.0, union.XMin);
            Assert.Equal(0.0, union.YMin);
            Assert.Equal(5.0, union.XMax);
            Assert.Equal(3.0, union.YMax);
            Assert.Same(SpatialReference.WGS84, union.SpatialReference);
        }

        [Fact]
        public void ExtentUnionWithNullReturnsAnEquivalentCopy()
        {
            var extent = new Extent { XMin = 1.0, YMin = 2.0, XMax = 3.0, YMax = 4.0, SpatialReference = SpatialReference.WGS84 };

            var union = extent.Union(null);

            Assert.Equal(extent, union);
            Assert.NotSame(extent, union);
        }

        [Fact]
        public void ExtentUnionTreatsNaNBoundsAsMissing()
        {
            var empty = new Extent
            {
                XMin = double.NaN,
                YMin = double.NaN,
                XMax = double.NaN,
                YMax = double.NaN,
                SpatialReference = SpatialReference.WGS84
            };
            var populated = new Extent { XMin = 1.0, YMin = 2.0, XMax = 3.0, YMax = 4.0, SpatialReference = SpatialReference.WGS84 };

            var union = empty.Union(populated);

            Assert.Equal(1.0, union.XMin);
            Assert.Equal(2.0, union.YMin);
            Assert.Equal(3.0, union.XMax);
            Assert.Equal(4.0, union.YMax);
        }

        [Fact]
        public void ExtentUnionRejectsMismatchedSpatialReferences()
        {
            var extent = new Extent { SpatialReference = SpatialReference.WGS84 };
            var other = new Extent { SpatialReference = SpatialReference.WebMercator };

            Assert.Throws<ArgumentException>(() => extent.Union(other));
        }

        [Fact]
        public void PointConvertsToGeoJsonPoint()
        {
            var point = new Point { X = 1.0, Y = 2.0 };

            var geoJson = Assert.IsType<GeoJsonPoint>(point.ToGeoJson());

            Assert.Equal("Point", geoJson.Type);
            Assert.Equal(new[] { 1.0, 2.0 }, geoJson.Coordinates);
        }

        [Fact]
        public void PolylineConvertsToGeoJsonLineStringWithFlattenedPaths()
        {
            var polyline = new Polyline
            {
                Paths = new PointCollectionList
                {
                    new PointCollection { new[] { 0.0, 0.0 }, new[] { 1.0, 1.0 } },
                    new PointCollection { new[] { 2.0, 2.0 } }
                }
            };

            var geoJson = Assert.IsType<GeoJsonLineString>(polyline.ToGeoJson());

            Assert.Equal("LineString", geoJson.Type);
            Assert.Equal(3, geoJson.Coordinates.Count);
            Assert.Equal(new[] { 2.0, 2.0 }, geoJson.Coordinates[2]);
        }

        [Fact]
        public void PolylineWithoutPathsConvertsToNullGeoJson()
        {
            var polyline = new Polyline { Paths = new PointCollectionList() };

            Assert.Null(polyline.ToGeoJson());
        }

        [Fact]
        public void MultiPointConvertsToGeoJsonMultiPoint()
        {
            var multiPoint = new MultiPoint { Points = new PointCollection { new[] { 1.0, 2.0 } } };

            var geoJson = Assert.IsType<GeoJsonLineString>(multiPoint.ToGeoJson());

            Assert.Equal("MultiPoint", geoJson.Type);
            Assert.Same(multiPoint.Points, geoJson.Coordinates);
        }

        [Fact]
        public void ExtentConvertsToClosedGeoJsonPolygonRing()
        {
            var extent = new Extent { XMin = 0.0, YMin = 0.0, XMax = 1.0, YMax = 1.0 };

            var geoJson = Assert.IsType<GeoJsonPolygon>(extent.ToGeoJson());

            Assert.Equal("Polygon", geoJson.Type);
            var ring = Assert.Single(geoJson.Coordinates);
            Assert.Equal(5, ring.Count);
            Assert.Equal(new[] { 0.0, 0.0 }, ring[0]);
            Assert.Equal(new[] { 1.0, 0.0 }, ring[1]);
            Assert.Equal(new[] { 1.0, 1.0 }, ring[2]);
            Assert.Equal(new[] { 0.0, 1.0 }, ring[3]);
            Assert.Equal(new[] { 0.0, 0.0 }, ring[4]);
        }

        [Fact]
        public void CloningAnExtentDeepCopiesItsSpatialReference()
        {
            var original = new Extent
            {
                XMin = 1.0,
                YMin = 2.0,
                XMax = 3.0,
                YMax = 4.0,
                SpatialReference = new SpatialReference { Wkid = 4326 }
            };

            var clone = (Extent)original.Clone();
            clone.SpatialReference.Wkid = 3857;

            Assert.NotSame(original.SpatialReference, clone.SpatialReference);
            Assert.Equal(4326, original.SpatialReference.Wkid.GetValueOrDefault());
            Assert.Equal(3857, clone.SpatialReference.Wkid.GetValueOrDefault());
        }

        [Fact]
        public void CloningAPointDeepCopiesItsSpatialReference()
        {
            var original = new Point { X = 1.0, Y = 2.0, SpatialReference = new SpatialReference { Wkid = 4326 } };

            var clone = (Point)original.Clone();
            clone.SpatialReference.Wkid = 3857;

            Assert.NotSame(original.SpatialReference, clone.SpatialReference);
            Assert.Equal(4326, original.SpatialReference.Wkid.GetValueOrDefault());
        }

        [Fact]
        public void PointsDifferWhenZOrMOrSpatialReferenceDiffer()
        {
            var baseline = new Point { X = 1.0, Y = 2.0, SpatialReference = SpatialReference.WGS84 };
            var same = new Point { X = 1.0, Y = 2.0, SpatialReference = SpatialReference.WGS84 };
            var withZ = new Point { X = 1.0, Y = 2.0, Z = 3.0, SpatialReference = SpatialReference.WGS84 };
            var withM = new Point { X = 1.0, Y = 2.0, M = 4.0, SpatialReference = SpatialReference.WGS84 };
            var otherSpatialReference = new Point { X = 1.0, Y = 2.0, SpatialReference = new SpatialReference { Wkid = 3857 } };

            Assert.Equal(baseline, same);
            Assert.Equal(baseline.GetHashCode(), same.GetHashCode());
            Assert.NotEqual(baseline, withZ);
            Assert.NotEqual(baseline, withM);
            Assert.NotEqual(baseline, otherSpatialReference);
        }

        [Fact]
        public void NoGeometryHasNoExtentCentreOrGeoJson()
        {
            var noGeometry = new NoGeometry();

            Assert.Null(noGeometry.GetExtent());
            Assert.Null(noGeometry.GetCenter());
            Assert.Null(noGeometry.ToGeoJson());
            Assert.IsType<NoGeometry>(noGeometry.Clone());
        }

        [Fact]
        public void PointConvertsToPointCollectionEntry()
        {
            var point = new Point { X = 3.0, Y = 4.0 };

            Assert.Equal(new[] { 3.0, 4.0 }, point.ToPointCollectionEntry());
        }

        [Fact]
        public void PointsConvertToASinglePointCollectionPath()
        {
            var points = new[]
            {
                new Point { X = 1.0, Y = 2.0 },
                new Point { X = 3.0, Y = 4.0 }
            };

            var paths = points.ToPointCollectionList();

            var path = Assert.Single(paths);
            Assert.Equal(2, path.Count);
            Assert.Equal(new[] { 1.0, 2.0 }, path[0]);
            Assert.Equal(new[] { 3.0, 4.0 }, path[1]);
        }
    }
}
