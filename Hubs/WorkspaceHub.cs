using CodeRoom.Core.Enums;
using CodeRoom.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace CodeRoom.Hubs
{
    [Authorize]
    public class WorkspaceHub:Hub
    {
        private readonly ILogger<WorkspaceHub> _logger;
        private readonly IFileSyncService _fileSyncService;
        private readonly IChatService _chatService;
        private readonly IActivityLogger _activityLogger;
        private readonly IWorkspacePermissionService _workspacePermissionService;
        private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _onlineUsers = new();
        private static readonly ConcurrentDictionary<string, string> _connectionToProject = new();

        public WorkspaceHub(ILogger<WorkspaceHub> logger,IFileSyncService fileSyncService,IChatService chatService,IActivityLogger activityLogger, IWorkspacePermissionService workspacePermissionService)
        {
            _logger = logger;
            _fileSyncService = fileSyncService;
            _chatService = chatService;
            _activityLogger = activityLogger;
            _workspacePermissionService = workspacePermissionService;
        }




        public async Task SendChatMessage(int projectId, string text)
        {
            
            var userId = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                throw new HubException("İstifadəçi tapılmadı (Unauthorized).");
            }

            try
            {
               
                var messageVm = await _chatService.SendAsync(projectId, userId, text);

                
                string groupName = $"project-{projectId}";
                await Clients.Group(groupName).SendAsync("ChatMessageReceived", messageVm);
            }
            catch (Exception ex)
            {
               
                await Clients.Caller.SendAsync("ChatError", ex.Message);
            }
        }


        public override async Task OnConnectedAsync()
        {
            _logger.LogInformation($"[SignalR] User Connected: {Context.ConnectionId}");

            await base.OnConnectedAsync();
        }


        public override async Task OnDisconnectedAsync(Exception? exception)
        {
           
            if (_connectionToProject.TryRemove(Context.ConnectionId, out var projectId))
            {
               
                if (_onlineUsers.TryGetValue(projectId, out var projectUsers))
                {
                    projectUsers.TryRemove(Context.ConnectionId, out var userName);

                  
                    string groupName = $"project-{projectId}";
                    var onlineList = projectUsers.Values.Distinct().ToList();

                    await Clients.Group(groupName).SendAsync("OnlineUsersUpdated", onlineList);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinProject(string projectId, string userName)
        {
            string groupName = $"project-{projectId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

           
            var projectUsers = _onlineUsers.GetOrAdd(projectId, _ => new ConcurrentDictionary<string, string>());
            projectUsers.TryAdd(Context.ConnectionId, userName);

          
            _connectionToProject.TryAdd(Context.ConnectionId, projectId);

         
            var onlineList = projectUsers.Values.Distinct().ToList();

            await Clients.Group(groupName).SendAsync("OnlineUsersUpdated", onlineList);

            var userId = Context.UserIdentifier; // Daxil olan istifadəçinin ID-si
            if (userId != null && int.TryParse(projectId, out int pId))
            {
                await _activityLogger.LogAsync(pId, userId, ActivityActionType.JoinedWorkspace, $"Otağa daxil oldu: {userName}");
            }


        }

        public async Task LeaveProject(string projectId)
        {
            string groupName = $"project-{projectId}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

           
            if (_onlineUsers.TryGetValue(projectId, out var projectUsers))
            {
                projectUsers.TryRemove(Context.ConnectionId, out _);

              
                var onlineList = projectUsers.Values.ToList();
                await Clients.Group(groupName).SendAsync("OnlineUsersUpdated", onlineList);
            }

            _logger.LogInformation($"[SignalR] Connection: {Context.ConnectionId} left {groupName}");
        }



        public async Task FileChanged(string projectId, string fileId, string content, long version)
        {
            var userId = Context.UserIdentifier;
            if (userId == null) return; // İstifadəçi yoxdursa dərhal rədd et

            // ==========================================
            // 1. TƏHLÜKƏSİZLİK (SECURITY FIRST)
            // ==========================================
            if (int.TryParse(projectId, out int pId))
            {
                bool canEdit = await _workspacePermissionService.CanEditAsync(pId, userId);
                if (!canEdit)
                {
                    // Əgər ancaq oxuya biləndirsə (Viewer), DƏRHAL BLOKLA!
                    await Clients.Caller.SendAsync("ChatError", "Siz yalnız izləyici (Viewer) rolundasınız, kodları dəyişə bilməzsiniz!");
                    return; // METOD BURADA DAYANIR! Aşağıdakı heç bir kod işləməyəcək.
                }
            }

            // ==========================================
            // 2. VERSIYA VƏ KONFLİKT YOXLAMASI
            // ==========================================
            bool isValidUpdate = _fileSyncService.TryUpdateFileVersion(fileId, version);
            if (!isValidUpdate)
            {
                _logger.LogWarning($"[Conflict] User {Context.ConnectionId} sent an outdated version ({version}) for file {fileId}");
                await Clients.Caller.SendAsync("FileConflictError", fileId, "File updated by another user.");
                return;
            }

            // ==========================================
            // 3. BROADCAST (YALNIZ DİGƏRLƏRİNƏ GÖNDƏRİRİK)
            // ==========================================
            string groupName = $"project-{projectId}";

            // Məndən (Caller) başqa qrupdakı hər kəsə yeni kodu göndər
            await Clients.OthersInGroup(groupName).SendAsync("ReceiveCodeChange", fileId, content, version);

            _logger.LogInformation($"[Sync] File {fileId} synced to version {version} in group {groupName}");
        }


        public async Task SendCursor(string projectId, string fileId, int lineNumber, int column)
        {
            string groupName = $"project-{projectId}";
           
            await Clients.OthersInGroup(groupName).SendAsync("ReceiveCursor", Context.ConnectionId, fileId, lineNumber, column);
        }




        // ==========================================
        // YENİ: WebRTC (Səs/Video) SİQNALLAŞMA METODLARI
        // ==========================================



        public async Task JoinVideoRoom(string roomId)
        {
            string groupName = $"video-room-{roomId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

           
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("PeerJoined");
        }


        public async Task SendOffer(string roomId, string offerDto)
        {
            string groupName = $"video-room-{roomId}";
            // Məndən başqa otaqdakı hər kəsə (1 nəfərə) təklifi göndər
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("ReceiveOffer", offerDto);
        }


        public async Task SendAnswer(string roomId, string answerDto)
        {
            string groupName = $"video-room-{roomId}";
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("ReceiveAnswer", answerDto);
        }


        public async Task SendIceCandidate(string roomId, string candidateDto)
        {
            string groupName = $"video-room-{roomId}";
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("ReceiveIceCandidate", candidateDto);
        }


        // ==========================================
        // DAY 25: MEDİA KONTROL (Səs və Kamera İdarəsi)
        // ==========================================
        public async Task SendMediaState(string roomId, string mediaType, bool isEnabled)
        {
            string groupName = $"video-room-{roomId}";
            // Otaqdakı digər adama mənim (səs/kamera) vəziyyətimi göndər
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync("ReceiveMediaState", mediaType, isEnabled);
        }


    }


    public class UserConnection
    {
        public int ProjectId { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
    }
}
