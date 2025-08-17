using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Net.payOS.Types;
using OhBau.Model.Payload.Request.Payment;
using OhBau.Model.Payload.Response;

namespace OhBau.Service.Interface
{
    public interface IPaymentService
    {
        Task<BaseResponse<CreatePaymentResult>> CreatePaymentUrlRegisterCreator(CreatePaymentRequest request);
        Task<BaseResponse<string>> PaymentReturn(string code, string id, bool cancel, string status);
    }
}
