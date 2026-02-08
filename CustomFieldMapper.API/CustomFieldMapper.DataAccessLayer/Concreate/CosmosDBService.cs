using Microsoft.Azure.Cosmos;
using SmartFieldMapper.DataAccessLayer.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SmartFieldMapper.DataAccessLayer.Concreate
{
    public class CosmosDBService: ICosmosDBService
    {
        private readonly ConcurrentDictionary<string, Lazy<Task<Container>>> _containers = new();

        public CosmosClient dbClient { get ; set; }
        public DatabaseResponse database { get; set; }

        private async Task<Container> CreateContainerAsync(string containerName)
        {
            var response = await database.Database.CreateContainerIfNotExistsAsync(containerName, "/partitionkey");
            return response.Container;
        }

        private async Task<Container> GetContainerAsync(string containerName)
        {
            var containerTask = _containers.GetOrAdd(
                containerName,
                name => new Lazy<Task<Container>>(() => CreateContainerAsync(name)));

            return await containerTask.Value;
        }

        public async Task AddItemAsync<T>(T item,string containerName)
        {
            try
            {
                var container = await GetContainerAsync(containerName);
                var response = await container.CreateItemAsync<T>(item);
            }
            catch(Exception ex)
            {

            }
        }
        public async Task DeleteItemAsync<T>(string id, string containerName, string partitionKey)
        {
            var container = await GetContainerAsync(containerName);
            await container.DeleteItemAsync<T>(id, new PartitionKey(partitionKey));
        }

        public async Task<T> GetItemAsync<T>(string id, string containerName, string partitionKey)
        {
            try
            {
                var container = await GetContainerAsync(containerName);
                ItemResponse<T> response = await container.ReadItemAsync<T>(id, new PartitionKey(partitionKey));
                return response.Resource;
            }
            catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return default(T);
                }
                else
                {
                    throw ex;
                }
            }
        }

        public async Task<IEnumerable<T>> GetItemsAsync<T>(string queryString,string containerName)
        {
            var container = await GetContainerAsync(containerName);
            List<T> results = new List<T>();
            using (FeedIterator<T> resultSetIterator = container.GetItemQueryIterator<T>(
               new QueryDefinition(queryString)
               ))
            {
                while (resultSetIterator.HasMoreResults)
                {
                    FeedResponse<T> response = await resultSetIterator.ReadNextAsync();
                    results.AddRange(response);
                }
            }
            return results;
        }

        public async Task UpdateItemAsync<T>(string id, T item, string containerName,string partitionKey)
        {
            var container = await GetContainerAsync(containerName);
            await container.UpsertItemAsync<T>(item, new PartitionKey(partitionKey));
        }

    }

}
