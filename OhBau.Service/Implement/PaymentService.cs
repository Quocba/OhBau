using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Net.payOS;
using Net.payOS.Types;
using OhBau.Model.Entity;
using OhBau.Model.Enum;
using OhBau.Model.Payload.Request.Payment;
using OhBau.Model.Payload.Response;
using OhBau.Model.Payload.Settings;
using OhBau.Model.Utils;
using OhBau.Repository.Interface;
using OhBau.Service.Interface;
using StackExchange.Redis;

namespace OhBau.Service.Implement
{
    public class PaymentService : BaseService<PaymentService>, IPaymentService
    {
        private readonly PayOS _payOS;
        private readonly PayOSSettings _payOSSettings;
        private readonly HttpClient _client;
        public PaymentService(IUnitOfWork<OhBauContext> unitOfWork, 
                              ILogger<PaymentService> logger, 
                              IMapper mapper, 
                              IHttpContextAccessor httpContextAccessor,
                              PayOS payOS, 
                              IOptions<PayOSSettings> settings,
                              HttpClient client) : base(unitOfWork, logger, mapper, httpContextAccessor)
        {
            _payOS = payOS;
            _client = client;
            _payOSSettings = settings.Value;
        }

        public async Task<BaseResponse<CreatePaymentResult>> CreatePaymentUrlRegisterCreator(CreatePaymentRequest request)
        {
            Guid? accountId = UserUtil.GetAccountId(_httpContextAccessor.HttpContext);

            var account = await _unitOfWork.GetRepository<Account>().SingleOrDefaultAsync(
                predicate: a => a.Id.Equals(accountId));

            if (account == null)
            {
                return new BaseResponse<CreatePaymentResult>
                {
                    status = StatusCodes.Status404NotFound.ToString(),
                    message = "Không tìm thấy tài khoản người dùng",
                    data = null
                };
            }

            var user = await _unitOfWork.GetRepository<Parent>().SingleOrDefaultAsync(
                predicate: u => u.AccountId.Equals(accountId));

            string buyerName = user.FullName;
            string buyerPhone = account.Phone;
            string buyerEmail = account.Email;

            var order = await _unitOfWork.GetRepository<Model.Entity.Order>().SingleOrDefaultAsync(
                predicate: o => o.OrderCode.Equals(request.OrderCode));

            if (order == null)
            {
                return new BaseResponse<CreatePaymentResult>
                {
                    status = StatusCodes.Status404NotFound.ToString(),
                    message = "Không tìm thấy đơn",
                    data = null
                };
            }

            Random random = new Random();
            long orderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var description = "Oh!Bau";
            var signatureData = new Dictionary<string, object>
                {
                    { "amount", order.TotalPrice },
                    { "cancelUrl", _payOSSettings.ReturnUrlFail },
                    { "description", description },
                    { "expiredAt", DateTimeOffset.Now.AddMinutes(10).ToUnixTimeSeconds() },
                    { "orderCode", order.OrderCode },
                    { "returnUrl", _payOSSettings.ReturnUrl }
                };

            var sortedSignatureData = new SortedDictionary<string, object>(signatureData);
            var dataForSignature = string.Join("&", sortedSignatureData.Select(p => $"{p.Key}={p.Value}"));
            var signature = ComputeHmacSha256(dataForSignature, _payOSSettings.ChecksumKey);

            DateTimeOffset expiredAt = DateTimeOffset.Now.AddMinutes(10);

            var paymentData = new PaymentData(
                orderCode: orderCode,
                amount: (int)order.TotalPrice,
                description: description,
                items: null,
                cancelUrl: _payOSSettings.ReturnUrlFail,
                returnUrl: _payOSSettings.ReturnUrl,
                signature: signature,
                buyerName: buyerName,
                buyerPhone: buyerPhone,
                buyerEmail: buyerEmail,

                buyerAddress: "HCM",
                expiredAt: (int)expiredAt.ToUnixTimeSeconds()
            );

       
            var paymentResult = await _payOS.createPaymentLink(paymentData);

            var addNewTransaction = new Model.Entity.Transaction
            {
                Id = orderCode,
                Provider = Model.Enum.PaymentTypeEnum.PayOs,
                Status = Model.Enum.PaymentStatusEnum.Pending,
                PaymentUrl = paymentResult.checkoutUrl,
                CreatedDate = DateTime.Now,
                OrderId  = order.Id,
                ExpireDate = DateTime.Now,
                Type = Model.Enum.TransactionTypeEnum.BuyProduct
            };

            await _unitOfWork.GetRepository<Model.Entity.Transaction>().InsertAsync(addNewTransaction);
            await _unitOfWork.CommitAsync();

            return new BaseResponse<CreatePaymentResult>
            {
                status = StatusCodes.Status200OK.ToString(),
                message = "Tạo link thành công",
                data = paymentResult,
            };
        }

        private string? ComputeHmacSha256(string data, string checksumKey)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(checksumKey)))
            {
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }

        public async Task<BaseResponse<string>> PaymentReturn(string code, string id, bool cancel, string status)
        {
            var getTransaction = await _unitOfWork.GetRepository<Model.Entity.Transaction>().SingleOrDefaultAsync(
                predicate: x => x.Id == long.Parse(id),
                include: i => i.Include(o => o.Order));

            if (getTransaction == null)
            {
                return new BaseResponse<string>
                {
                    status = StatusCodes.Status404NotFound.ToString(),
                    message = "Not found",
                    data = null
                };
            }
            else
            {
                if (code == "00" && status == "PAID" && cancel == false)
                {
                    getTransaction.Status = PaymentStatusEnum.Paid;
                    getTransaction.Order.PaymentStatus = PaymentStatusEnum.Paid;

                    _unitOfWork.GetRepository<Model.Entity.Transaction>().UpdateAsync(getTransaction);
                    await _unitOfWork.CommitAsync();

                    double totalPrice = 0;
                    await _unitOfWork.BeginTransactionAsync();

                        var getOrderDetailByOrderCode = await _unitOfWork.GetRepository<OrderDetail>()
                            .GetListAsync(predicate: x => x.OrderId == getTransaction.Order.Id && x.Order.PaymentStatus == PaymentStatusEnum.Paid,
                                          include: x => x.Include(x => x.Order));

                        foreach (var deleteItem in getOrderDetailByOrderCode)
                        {
                            var getCartItem = await _unitOfWork.GetRepository<CartItems>().SingleOrDefaultAsync(
                                predicate: x => x.ProductId == deleteItem.ProductId);

                            if (getCartItem != null)
                            {
                                var getProduct = await _unitOfWork.GetRepository<Product>().GetByConditionAsync(x => x.Id == getCartItem.ProductId);
                                getProduct.Quantity = getProduct.Quantity - getCartItem.Quantity;
                                totalPrice += getCartItem.UnitPrice * getCartItem.Quantity;
                                _unitOfWork.GetRepository<CartItems>().DeleteAsync(getCartItem);
                                _unitOfWork.GetRepository<Product>().UpdateAsync(getProduct);
                            }
                        }

                        var getCart = await _unitOfWork.GetRepository<Cart>().GetByConditionAsync(x => x.AccountId == getTransaction.Order.AccountId);
                        if (getCart != null)
                        {
                            getCart.TotalPrice = getCart.TotalPrice - totalPrice;
                            _unitOfWork.GetRepository<Cart>().UpdateAsync(getCart);
                        }
                        await _unitOfWork.CommitAsync();
                        await _unitOfWork.CommitTransactionAsync();

                        return new BaseResponse<string>
                        {
                            status = StatusCodes.Status200OK.ToString(),
                            message = "Payment Success",
                            data = null
                        };
                    }

                else
                {
                    getTransaction.Status = PaymentStatusEnum.Cancelled;
                    getTransaction.Order.PaymentStatus = PaymentStatusEnum.Cancelled;

                    _unitOfWork.GetRepository<Model.Entity.Transaction>().UpdateAsync(getTransaction);
                    await _unitOfWork.CommitAsync();
                    return new BaseResponse<string>
                    {
                        status = StatusCodes.Status200OK.ToString(),
                        message = "Payment Canceled",
                        data = null
                        
                    };
                }
            }
            }
        }
    }
