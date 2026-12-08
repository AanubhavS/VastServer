using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ScheduleChannelController : ControllerBase
    {
        private readonly TruCastContext _dbContext;
        private readonly ErrorResponseService _errorResponseService;
        public ScheduleChannelController(TruCastContext dbContext, ErrorResponseService errorResponseService)
        {
            _dbContext = dbContext;
            _errorResponseService = errorResponseService;
        }

        //[HttpPost("CreateScheduleMultiple")]
        //public async Task<IActionResult> CreateScheduleMultiple([FromForm] ChannelSchedulerAddRequestMultiple model)
        //{
        //    if (model == null || model.UserId <= 0 || model.ChannelSchedulerTime == null || !model.ChannelSchedulerTime.Any())
        //    {
        //        var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
        //        return BadRequest(errorResponse);
        //    }

        //    try
        //    {
        //        List<ChannelScheduler> toDeleteSch = await _dbContext.ChannelScheduler.Where(x => x.UserId == model.UserId).ToListAsync();
        //        if (toDeleteSch != null && toDeleteSch.Count > 0)
        //        {
        //            _dbContext.RemoveRange(toDeleteSch);
        //            await _dbContext.SaveChangesAsync();
        //        }
        //        var schedulesToAdd = new List<ChannelScheduler>();
        //        foreach (var scheduleTime in model.ChannelSchedulerTime)
        //        {

        //            schedulesToAdd.Add(new ChannelScheduler
        //            {
        //                ChannelId = scheduleTime.ChannelId,
        //                UserId = model.UserId,
        //                IpAddress = model.IpAddress,
        //                StartTime = scheduleTime.StartTime,
        //                EndTime = scheduleTime.EndTime,
        //                ScheduleDay = scheduleTime.ScheduleDay,
        //                ScheduleDayName = scheduleTime.ScheduleDayName,
        //            });


        //        }

        //        // Add new schedules
        //        _dbContext.ChannelScheduler.AddRange(schedulesToAdd);
        //        await _dbContext.SaveChangesAsync();


        //        var response = new
        //        {
        //            Status = 200,
        //            Message = "Channel schedules created/updated successfully"
        //        };
        //        return Ok(response);


        //    }
        //    catch (Exception ex)
        //    {
        //        var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
        //        return StatusCode(500, errorResponse);
        //    }
        //}

        [HttpPost("CreateSchedule")]
        public async Task<IActionResult> CreateSchedule([FromForm] ChannelSchedulerAddRequest model)
        {
            if (model == null || model.ChannelId <= 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }
            try
            {
                // Find the existing channel by ID
                bool isOverlapping = await _dbContext.ChannelScheduler.AnyAsync(s =>
          s.UserId == model.UserId &&
          s.ScheduleDay == model.ScheduleDay &&
          ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
           (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
           (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

                if (isOverlapping)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(409, "Schedule conflicts with an existing entry.");
                    return Conflict(errorResponse);
                }

                var checkBgColor = _dbContext.ChannelScheduler
     .Where(x => x.UserId == model.UserId && x.ChannelId != model.ChannelId).ToList().FirstOrDefault(x => x.BgColor == model.BgColor);
                if (checkBgColor != null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(201, "Background color already set for another channel");
                    return BadRequest(errorResponse);
                }


                ChannelScheduler scheduler = new()
                {
                    ChannelId = model.ChannelId,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    ScheduleDay = model.ScheduleDay,
                    IpAddress = model.IpAddress,
                    UserId = model.UserId,
                    ScheduleDayName = model.ScheduleDayName,
                    BgColor = model.BgColor,
                    FontColor = model.FontColor
                };


                _dbContext.ChannelScheduler.Add(scheduler);
                await _dbContext.SaveChangesAsync();
                var findExistColor = _dbContext.ChannelScheduler.Where(x => x.UserId == model.UserId && x.ChannelId == model.ChannelId).ToList();
                if (findExistColor != null && findExistColor.Count > 0)
                {
                    foreach (var item in findExistColor)
                    {
                        item.BgColor = model.BgColor;
                        item.FontColor = model.FontColor;
                        _dbContext.ChannelScheduler.Entry(item).State = EntityState.Modified;
                    }
                    await _dbContext.SaveChangesAsync();
                }
                var response = new
                {
                    Status = 200,
                    Message = "Channel schedule created successfully",
                    Details = scheduler
                };

                return Ok(response);


            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpPost("UpdateSchedule")]
        public async Task<IActionResult> UpdateSchedule([FromForm] ChannelSchedulerAddRequest model)
        {
            if (model == null || model.Id <= 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }
            try
            {
                // Find the existing channel by ID
                ChannelScheduler channelScheduler = await _dbContext.ChannelScheduler.FirstOrDefaultAsync(x => x.Id == model.Id);
                if (channelScheduler != null)
                {
                    bool isOverlapping = await _dbContext.ChannelScheduler.AnyAsync(s =>
                    s.Id != model.Id &&
                    s.UserId == model.UserId &&
      s.ScheduleDay == model.ScheduleDay &&
      ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
       (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
       (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

                    if (isOverlapping)
                    {
                        var errorResponse = _errorResponseService.CreateErrorResponse(409, "Schedule conflicts with an existing entry.");
                        return Conflict(errorResponse);
                    }

                    // Create new schedule
                    channelScheduler.ChannelId = model.ChannelId;
                    channelScheduler.StartTime = model.StartTime;
                    channelScheduler.EndTime = model.EndTime;
                    channelScheduler.ScheduleDay = model.ScheduleDay;
                    channelScheduler.IpAddress = model.IpAddress;
                    channelScheduler.UserId = model.UserId;
                    channelScheduler.ScheduleDayName = model.ScheduleDayName;
                    channelScheduler.BgColor = model.BgColor;
                    channelScheduler.FontColor = model.FontColor;
                    _dbContext.Entry(channelScheduler).State = EntityState.Modified;
                    await _dbContext.SaveChangesAsync();
                    var findExistColor = _dbContext.ChannelScheduler.Where(x => x.UserId == model.UserId && x.ChannelId == model.ChannelId).ToList();
                    if (findExistColor != null && findExistColor.Count > 0)
                    {
                        foreach (var item in findExistColor)
                        {
                            item.BgColor = model.BgColor;
                            item.FontColor = model.FontColor;
                            _dbContext.ChannelScheduler.Entry(item).State = EntityState.Modified;
                        }
                        await _dbContext.SaveChangesAsync();
                    }
                    var response = new
                    {
                        Status = 200,
                        Message = "Channel schedule updated successfully",
                        Details = channelScheduler
                    };
                    return Ok(response);
                }

                else
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(201, "Channel Dont Exist");
                    return BadRequest(errorResponse);
                }


            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        //[HttpPost("GetScheduleMultiple")]
        //public async Task<IActionResult> GetScheduleMultiple([FromForm] int channelId, [FromForm] int userId)
        //{
        //    if (channelId == null || userId == null)
        //    {
        //        var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
        //        return BadRequest(errorResponse);
        //    }
        //    try
        //    {
        //        var checkByUserAndChannel = await _dbContext.ChannelScheduler.Where(x => x.UserId == userId && x.ChannelId == channelId).ToListAsync();
        //        if (checkByUserAndChannel.Count > 0)
        //        {
        //            var response = new
        //            {
        //                Status = 200,
        //                Message = "Channel schedules found successfully",
        //                Details = checkByUserAndChannel
        //            };
        //            return Ok(response);

        //        }
        //        else
        //        {
        //            var response = new
        //            {
        //                Status = 200,
        //                Message = "Channel schedules not found successfully",
        //            };
        //            return Ok(response);
        //        }


        //    }
        //    catch (Exception ex)
        //    {
        //        var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
        //        return StatusCode(500, errorResponse);
        //    }
        //}

        [HttpGet("GetSchedule")]
        public async Task<IActionResult> GetSchedule([FromQuery] int Id = 0)
        {
            try
            {

                if (Id == 0)
                {
                    var schedules = await _dbContext.ChannelScheduler.ToListAsync();

                    var formattedSchedules = schedules.Select(s => new
                    {
                        s.Id,
                        s.ChannelId,
                        s.UserId,
                        UserName = _dbContext.UserDetails.FirstOrDefault(u => u.Id == s.UserId)?.FirstName,
                        ChannelName = _dbContext.ChannelDetails.FirstOrDefault(c => c.ID == s.ChannelId)?.ChannelName,
                        s.IpAddress,
                        s.StartTime,
                        s.EndTime,
                        StartTimeStr = DateTime.Today.Add(s.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
                        EndTimeStr = DateTime.Today.Add(s.EndTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
                        s.ScheduleDay,
                        s.ScheduleDayName,
                        s.BgColor,
                        s.FontColor
                    }).ToList();

                    return Ok(formattedSchedules);
                }
                else
                {
                    var schedules = await _dbContext.ChannelScheduler.Where(x => x.UserId == Id).ToListAsync();

                    var formattedSchedules = schedules.Select(s => new
                    {
                        s.Id,
                        s.ChannelId,
                        s.UserId,
                        ChannelName = _dbContext.ChannelDetails.FirstOrDefault(c => c.ID == s.ChannelId)?.ChannelName,
                        s.StartTime,
                        s.EndTime,
                        StartTimeStr = DateTime.Today.Add(s.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
                        EndTimeStr = DateTime.Today.Add(s.EndTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
                        s.ScheduleDay,
                        s.ScheduleDayName,
                        s.BgColor,
                        s.FontColor
                    }).ToList();

                    return Ok(formattedSchedules);
                }
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpDelete("DeleteSchedule")]
        public async Task<IActionResult> DeleteSchedule([FromQuery] int Id)
        {
            if (Id == 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }

            try
            {
                var checkById = await _dbContext.ChannelScheduler.FirstOrDefaultAsync(x => x.Id == Id);

                if (checkById == null)
                {
                    var responseNotFound = new
                    {
                        Status = 404,
                        Message = "Schedule not found"
                    };
                    return NotFound(responseNotFound);
                }

                _dbContext.ChannelScheduler.Remove(checkById);
                await _dbContext.SaveChangesAsync();

                var response = new
                {
                    Status = 200,
                    Message = "Schedule removed successfully"
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpPost("GetChannelColor")]
        public async Task<IActionResult> GetChannelColor([FromForm] int channelId, [FromForm] int userId, CancellationToken cancellationToken)
        {
            if (channelId == 0 || userId == 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }

            try
            {
                var getcolor = await _dbContext.ChannelScheduler.Where(x => x.ChannelId == channelId && x.UserId == userId).Select(x => new { x.BgColor, x.FontColor }).FirstOrDefaultAsync(cancellationToken);

                if (getcolor != null)
                {
                    return Ok(getcolor);
                }
                var response = new
                {
                    Status = 201,
                    Message = "Channel color not set yet"
                };
                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }
    }
}
