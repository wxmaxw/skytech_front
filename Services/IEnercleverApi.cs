using System.Collections.Generic;
using System.Threading.Tasks;
using Refit;
using skytech_front.Models;

namespace skytech_front.Services
{
    public interface IEnercleverApi
    {
        [Get("/api/login/index")]
        Task<string> GetJwtToken([Header("Authorization")] string bearerToken);

        [Get("/api/alarms/get")]
        Task<List<Alarm>> GetAlarms(
            [Query] string StartDate = null,
            [Query] string EndDate = null,
            [Query] bool? IsActive = null);

        [Get("/api/consumptions/getelectricconsumption")]
        Task<List<ConsumptionData>> GetElectricConsumption(
            [Query] string StartDate,
            [Query] string EndDate = null,
            [Query] int DateRangeType = 1,
            [Query(CollectionFormat.Multi)] int[] LocationTreeIds = null);

        [Get("/api/sensors/getcarbondioxide")]
        Task<List<SensorData>> GetCarbondioxide(
            [Query] string StartDate,
            [Query] string EndDate = null,
            [Query] int DateRangeType = 1);

        [Get("/api/sensors/getairquality")]
        Task<List<SensorData>> GetAirQuality(
            [Query] string StartDate,
            [Query] string EndDate = null,
            [Query] int DateRangeType = 1,
            [Query(CollectionFormat.Multi)] int[] LocationTreeIds = null);

        [Get("/api/customerparamsinfo/getbranches")]
        Task<List<Branch>> GetBranches();

        [Get("/api/customerparamsinfo/getthings")]
        Task<List<Thing>> GetThings();
        
        [Get("/api/customerparamsinfo/getthingtypes")]
        Task<List<ThingType>> GetThingTypes([Query] string language = "tr");

        [Get("/api/customs/getcustomdata")]
        Task<List<CustomData>> GetCustomData(
            [Query] string StartDate,
            [Query] string EndDate = null,
            [Query] int DateRangeType = 1,
            [Query(CollectionFormat.Multi)] int[] ReadingTypeIds = null,
            [Query(CollectionFormat.Multi)] int[] LocationTreeIds = null);

        [Get("/api/customerparamsinfo/getlocationtree")]
        Task<List<LocationTree>> GetLocationTree();

        [Get("/api/customerparamsinfo/getdatapointdetail")]
        Task<List<DataPointDetail>> GetDatapointDetail();
    }
}
