using Api.Database;
using Api.Repositories;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [Authorize(Roles = RoleRepository.Admin)]
    [ApiController]
    [Route("[controller]")]
    public sealed class AdminController : ControllerBase
    {
        private readonly CasinoDbContext _dbContext;
        private readonly RouletteService _rouletteService;

        public AdminController(CasinoDbContext dbContext, RouletteService rouletteService)
        {
            _dbContext = dbContext;
            _rouletteService = rouletteService;
        }

        [HttpGet("Users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _dbContext.Users.ToListAsync();

            return Ok(users);
        }

        [HttpGet("Users/{id}")]
        public async Task<IActionResult> GetUserById(string id)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id);

            if (user != null)
            {
                return Ok(user);
            }

            return NotFound();
        }

        [HttpGet("RandomExample")]
        public IActionResult RandomExample()
        {
            // https://web.archive.org/web/20160405210208/http://www.csgodouble.com/rolls.php
            // https://web.archive.org/web/20160406022953/http://www.csgodouble.com/rolls.php?date=2016-04-04

            var random = new RouletteRandom(
                "dbbabb5e1ad5e6481f458169fcf0094c35fff344f83efd7187748e4d2a192176",
                "1819213238"
            );

            var round = 250920;

            var rolls = Enumerable
                .Range(0, 10)
                .Select(n => random.GenerateRoll(round + n))
                .ToArray();

            return Ok(rolls);
        }

        [HttpGet("GenerateRolls")]
        public IActionResult GenerateRolls(string serverSeed, string lottery, int round, int count)
        {
            var random = new RouletteRandom(serverSeed, lottery);

            var rolls = Enumerable
                .Range(0, count)
                .Select(n => random.GenerateRoll(round + n))
                .ToArray();

            return Ok(rolls);
        }

        [HttpGet("PredictRolls")]
        public IActionResult PredictRolls()
        {
            var rolls = _rouletteService.PredictRolls(10);

            return Ok(rolls);
        }

        [HttpGet("UpdateUserBalance/{userId}/{amount}")]
        public async Task<IActionResult> UpdateUserBalance(string userId, int amount)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return BadRequest();
            }

            user.Balance = amount;

            await _dbContext.SaveChangesAsync();

            return Ok();
        }

        [HttpGet("ExportRollsToCsv")]
        public async Task<IActionResult> ExportRollsToCsv()
        {
            var rollsAtDate = await _dbContext
                .RouletteRollsAtDate.Include(x => x.Rolls)
                .ToListAsync();

            var text = ExportToCsv.Stringify(rollsAtDate);
            var bytes = System.Text.Encoding.UTF8.GetBytes(text);

            return File(bytes, "text/csv", "rolls.csv");
        }
    }
}
