using API.Data;
using API.Extensions;
using API.Models;
using API.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace API.Hubs
{
    [Authorize]
    public class ChatHub(UserManager<AppUser>userManager,AppDbContext context):Hub
    {
        public static readonly ConcurrentDictionary<string, OnlineUserDto> onlineUsers = new ();

        public async Task SendMessage(MessageRequestDto message)
        {
            var senderId = Context.User?.Identity?.Name;
            var receiverId = message.ReceiverId;

            var newMessage = new Message
            {
                Sender = await userManager.FindByNameAsync(senderId),
                Receiver = await userManager.FindByNameAsync(receiverId),
                IsRead =false,
                CreateDate = DateTime.UtcNow,
                Content= message.Content
            };
            context.Messages.Add(newMessage);
            await context.SaveChangesAsync();

            await Clients.User(receiverId).SendAsync("ReceiveMessage", newMessage);

        }

        public async Task NotifyTyping(string receiverUserName)
        {
            var senderUserName = Context.User?.Identity?.Name;
            if(senderUserName is null)
            {
                return;
            }
            var connectionId=onlineUsers.Values.FirstOrDefault(u=>u.UserName== receiverUserName)?.ConnectionId;
            if(connectionId is not null)
            {
                await Clients.Client(connectionId).SendAsync("NotifyTypingToUser", senderUserName);
            }
        }

        public async Task LoadMessages(string receiverId,int pageNo = 1)
        {
            int pageSize = 20;
            var userName = Context.User!.Identity!.Name;
            var currentUser  = await userManager.FindByNameAsync(userName);
            if (currentUser is null) {
                return;
            }
            List<MessageResponseDto> messages = await context.Messages.Where(x=>x.ReceiverId == currentUser!.Id && x.SenderId==receiverId || x.SenderId==currentUser!.Id && x.ReceiverId==receiverId).OrderByDescending(x=>x.CreateDate).Skip((pageNo-1)*pageSize).Take(pageSize).OrderBy(x=>x.CreateDate).Select(x=> new MessageResponseDto
            {
                Id=x.Id,
                SenderId=x.SenderId,
                ReceiverId=x.ReceiverId,
                Content=x.Content,
                CreateDate=x.CreateDate
            }).ToListAsync();

            foreach(var message in messages)
            {
                var msg=await context.Messages.FirstOrDefaultAsync(x=>x.Id==message.Id);
                if(msg !=null && msg.ReceiverId== currentUser.Id)
                {
                    msg.IsRead=true;
                    await context.SaveChangesAsync();
                }
            }
            await Clients.User(currentUser.Id).SendAsync("ReceiveMessageList", messages);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userName = Context.User?.Identity?.Name;
            onlineUsers.TryRemove(userName!, out _);
            await Clients.All.SendAsync("OnlineUsers", await GetAllusers());
        }
        public async override Task OnConnectedAsync()
        {
            var httpContext = Context.GetHttpContext();
            var receiverId  = httpContext?.Request.Query["senderId"].ToString();
            var userName    = Context.User?.Identity?.Name;
            var currentUser = await userManager.FindByNameAsync(userName);
            var connectionId= Context.ConnectionId;

            if(onlineUsers.ContainsKey(connectionId))
            {
                onlineUsers[userName].ConnectionId= connectionId;
            }
            else
            {
                var user = new OnlineUserDto
                {
                    UserName= userName,
                    ConnectionId= connectionId,
                    ProfileImage = currentUser?.ProfileImage,
                    FullName = currentUser?.FullName,
                };
                onlineUsers.TryAdd(userName, user);
                await Clients.AllExcept(connectionId).SendAsync("Notify", currentUser);

            }
            if(!string.IsNullOrEmpty(receiverId))
            {
                await LoadMessages(receiverId);
            }
            await Clients.All.SendAsync("OnlineUsers", await GetAllusers());
        }

        private async Task<IEnumerable<OnlineUserDto>> GetAllusers()
        {
            var userName = Context.User!.GetUserName();
            var onlineUsersSet = new HashSet<string>(onlineUsers.Keys);

            var users  = await userManager.Users.Select(u=> new OnlineUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                FullName = u.FullName,
                ProfileImage = u.ProfileImage,
                IsOnline = onlineUsersSet.Contains(u.UserName),
                UnreadCount=context.Messages.Count(x=>x.ReceiverId== userName && x.SenderId == u.Id && !x.IsRead)
            }).OrderByDescending(u=>u.IsOnline).ToListAsync();

            return users;
        }
    }
}
