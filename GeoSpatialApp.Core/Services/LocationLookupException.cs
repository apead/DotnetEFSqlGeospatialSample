namespace GeoSpatialApp.Core.Services;

public sealed class LocationLookupException(string message, Exception? innerException = null)
    : Exception(message, innerException);
