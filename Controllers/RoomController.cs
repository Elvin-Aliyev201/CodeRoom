using CodeRoom.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CodeRoom.Controllers
{
    public class RoomController:Controller
    {
        private readonly IRoomService _roomService;

        public RoomController(IRoomService roomService)
        {
            _roomService = roomService;
        }


        [HttpGet("Workspace/{projectId}/Rooms")]
        public async Task<IActionResult> GetRooms(int projectId)
        {
            var rooms = await _roomService.GetActiveRoomsByProjectAsync(projectId);
            return Json(rooms);
        }


        [HttpPost("Workspace/{projectId}/Rooms")]
        public async Task<IActionResult> CreateRoom(int projectId, [FromBody] string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName)) return BadRequest(new { success = false, message = "Ad boş ola bilməz" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Unauthorized();

            try
            {
                var room = await _roomService.CreateRoomAsync(projectId, roomName, userId);
                return Json(new { success = true, room });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }


        [HttpGet("Rooms/{id}")]
        public async Task<IActionResult> RoomPage(int id)
        {
            var room = await _roomService.GetRoomAsync(id);
            if (room == null || !room.IsActive) return NotFound("Otaq tapılmadı və ya artıq bağlanıb.");
            return View(room);
        }
    }
}
