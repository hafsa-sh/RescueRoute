using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RescueRoute.Data;
using RescueRoute.Models;
using RescueRoute.Repositories;
using Xunit;

namespace RescueRoute.Tests
{
    public class EmergencyRequestRepositoryTests : IDisposable
    {
        private readonly ApplicationDbContext _context;

        private readonly MemoryCache _cache;

        private readonly EmergencyRequestRepository _repository;

        public EmergencyRequestRepositoryTests()
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseInMemoryDatabase(
                        databaseName: Guid.NewGuid().ToString())
                    .Options;

            _context = new ApplicationDbContext(options);

            _cache = new MemoryCache(
                new MemoryCacheOptions());

            _repository =
                new EmergencyRequestRepository(
                    _context,
                    _cache);
        }


        // Create Test Request

        private EmergencyRequest CreateSampleRequest()
        {
            return new EmergencyRequest
            {
                RequesterId = "test-requester",

                AssistanceNeeded = "Food and water",

                Location = "Lahore",

                Urgency = "High",

                Details = "Emergency food required.",

                Status = "Pending Review"
            };
        }


        // CREATE TEST

        [Fact]
        public async Task AddAsync_ShouldCreateRequest()
        {
            // Arrange

            var request = CreateSampleRequest();


            // Act

            await _repository.AddAsync(request);

            _context.ChangeTracker.Clear();


            // Assert

            var savedRequest =
                await _context.EmergencyRequests
                    .FindAsync(request.Id);

            Assert.NotNull(savedRequest);

            Assert.True(request.Id > 0);

            Assert.Equal(
                "Food and water",
                savedRequest.AssistanceNeeded);
        }


        // READ TEST

        [Fact]
        public async Task GetByIdAsync_ShouldReturnRequest()
        {
            // Arrange

            var request = CreateSampleRequest();

            _context.EmergencyRequests.Add(request);

            await _context.SaveChangesAsync();

            _context.ChangeTracker.Clear();


            // Act

            var result =
                await _repository.GetByIdAsync(request.Id);


            // Assert

            Assert.NotNull(result);

            Assert.Equal(request.Id, result.Id);

            Assert.Equal("Lahore", result.Location);
        }


        // UPDATE TEST

        [Fact]
        public async Task UpdateAsync_ShouldUpdateRequest()
        {
            // Arrange

            var request = CreateSampleRequest();

            _context.EmergencyRequests.Add(request);

            await _context.SaveChangesAsync();

            request.Status = "Under Review";


            // Act

            await _repository.UpdateAsync(request);

            _context.ChangeTracker.Clear();


            // Assert

            var updatedRequest =
                await _context.EmergencyRequests
                    .FindAsync(request.Id);

            Assert.NotNull(updatedRequest);

            Assert.Equal(
                "Under Review",
                updatedRequest.Status);
        }


        // DELETE TEST

        [Fact]
        public async Task DeleteAsync_ShouldRemoveRequest()
        {
            // Arrange

            var request = CreateSampleRequest();

            _context.EmergencyRequests.Add(request);

            await _context.SaveChangesAsync();


            // Act

            await _repository.DeleteAsync(request);

            _context.ChangeTracker.Clear();


            // Assert

            var deletedRequest =
                await _context.EmergencyRequests
                    .FindAsync(request.Id);

            Assert.Null(deletedRequest);
        }


        // Release Test Resources

        public void Dispose()
        {
            _context.Dispose();

            _cache.Dispose();
        }
    }
}