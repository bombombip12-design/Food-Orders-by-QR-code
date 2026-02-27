using Microsoft.AspNetCore.SignalR;

namespace abc.Hubs
{
    public class OrderHub : Hub
    {
        //public async Task SendOrderToStaff(object order)
        //{
        //    // Gửi thông tin đến tất cả nhân viên
        //    await Clients.Group("staff").SendAsync("ReceiveOrder", order);
        //}
        public async Task CallStaff(object data)
        {
            Console.WriteLine("📞 CallStaff được gọi");
            await Clients.All.SendAsync("ReceiveStaffCall", data); // ← Không dùng group
        }


        public override Task OnConnectedAsync()
        {
            var isStaff = Context.GetHttpContext().User.IsInRole("staff");
            if (isStaff)
            {
                Groups.AddToGroupAsync(Context.ConnectionId, "staff");
            }
            return base.OnConnectedAsync();
        }

        public async Task JoinTableGroup(int tableId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"table_{tableId}");
        }

        public async Task LeaveTableGroup(int tableId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"table_{tableId}");
        }
    }
}
