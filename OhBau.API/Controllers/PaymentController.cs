using Microsoft.AspNetCore.Mvc;
using VNPayService.DTO;
using VNPayService;
using OhBau.Service.Interface;
using OhBau.API.Constants;
using OhBau.Model.Payload.Response;
using Net.payOS.Types;
using OhBau.Model.Payload.Request.Payment;

namespace OhBau.API.Controllers
{
    //[ApiController]
    //[Route("api/v1/payment")]
    public class PaymentController : BaseController<PaymentController>
    {
        //private readonly IVnPayService _vnPayService;
        //private readonly ILogger<PaymentController> _logger;
        private readonly IPaymentService _paymentService;

        public PaymentController(ILogger<PaymentController> logger, IPaymentService paymentService) : base(logger)
        {
            _paymentService = paymentService;
        }

        [HttpPost(ApiEndPointConstant.Payment.CreatePayment)]
        [ProducesResponseType(typeof(BaseResponse<CreatePaymentResult>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(BaseResponse<CreatePaymentResult>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(BaseResponse<CreatePaymentResult>), StatusCodes.Status404NotFound)]
        [ProducesErrorResponseType(typeof(ProblemDetails))]
        public async Task<IActionResult> CreatePayment([FromBody] CreatePaymentRequest request)
        {
            var response = await _paymentService.CreatePaymentUrlRegisterCreator(request);
            return StatusCode(int.Parse(response.status), response);
        }

        [HttpGet("payment-return")]
        public async Task<IActionResult> PaymentReturn([FromQuery]string code, [FromQuery]string id, [FromQuery]bool cancel, [FromQuery]string status)
        {
            try
            {
                var response = await _paymentService.PaymentReturn(code, id, cancel, status);
                return StatusCode(int.Parse(response.status), response);
            }
            catch (Exception ex) { 
            
                _logger.LogError("[Return Payment API] " + ex.Message,ex.StackTrace);
                return StatusCode(500,ex.ToString());
            }
        }
        //public PaymentController(IVnPayService vnPayService, ILogger<PaymentController> logger,)
        //{
        //    _logger = logger;
        //    _vnPayService = vnPayService;
        //}

        //[HttpGet("create-payment")]
        //public async Task<IActionResult> CreatePayment([FromQuery] CreateOrder request)
        //{
        //    try
        //    {
        //        var result = await _vnPayService.CreatePayment(request);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError("VN Pay Create Payment API]", ex.Message, ex.StackTrace);
        //        return StatusCode(500, ex.ToString());
        //    }
        //}

        //[HttpGet("booking/{id}")]
        //public async Task<IActionResult> CreatePaymentBooking([FromRoute] Guid id)
        //{
        //    try
        //    {
        //        var result = await _vnPayService.CreatePaymentBooking(id);
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError("VN Pay Create Payment API]", ex.Message, ex.StackTrace);
        //        return StatusCode(500, ex.ToString());
        //    }
        //}

        //[HttpGet("return-payment")]
        //public async Task<IActionResult> ReturnPayment()
        //{
        //    try
        //    {
        //        var result = await _vnPayService.VnPayReturn();
        //        return Ok(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError("[Return VN Pay Payment]", ex.Message, ex.StackTrace);
        //        return StatusCode(500, ex.ToString());

        //    }
        //}

        //[HttpGet("process-payment")]
        //public async Task<IActionResult> ProcessPayment()
        //{
        //    try
        //    {
        //        var queryParams = HttpContext.Request.Query
        //                   .ToDictionary(k => k.Key, v => v.Value.ToString());

        //        var result = await _vnPayService.ProcessVnPayReturn(queryParams);

        //        if (result.IsSuccessful)
        //        {
        //            return Ok(result);
        //        }

        //        return BadRequest(result);
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex.Message, ex.StackTrace);
        //        return StatusCode(500,ex.ToString());
        //    }
        //}
    }
}
