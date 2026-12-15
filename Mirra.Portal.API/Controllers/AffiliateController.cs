using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mirra_Portal_API.Exceptions;
using Mirra_Portal_API.Helper;
using Mirra_Portal_API.Model;
using Mirra_Portal_API.Model.Requests;
using Mirra_Portal_API.Model.Responses;
using Mirra_Portal_API.Security;
using Mirra_Portal_API.Services.Interfaces;

namespace Mirra_Portal_API.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    [Produces("application/json")]
    public class AffiliateController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IAffiliateService _affiliateService;
        private readonly IdentityHelper _identityHelper;
        private readonly ILogger<AffiliateController> _logger;

        public AffiliateController(IMapper mapper, IAffiliateService affiliateService, IdentityHelper identityHelper, ILogger<AffiliateController> logger)
        {
            _mapper = mapper;
            _affiliateService = affiliateService;
            _identityHelper = identityHelper;
            _logger = logger;
        }

        [HttpPost("register")]
        public Task<IActionResult> Register([FromBody] AffiliateRegisterRequest request)
        {
            return handle(async () =>
            {
                var affiliate = await _affiliateService.Register(_mapper.Map<Affiliate>(request));
                return Ok(_mapper.Map<AffiliateResponse>(affiliate));
            });
        }

        [HttpPost("activate")]
        public Task<IActionResult> Activate([FromBody] AffiliateActivateRequest request)
        {
            return handle(async () => Ok(toLoginResponse(
                await _affiliateService.ActivateEmail(request.Email, request.Code, request.ExternalLoginTicket))));
        }

        [HttpPost("login")]
        public Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            return handle(async () => Ok(toLoginResponse(await _affiliateService.Login(request.Email, request.Password))));
        }

        [HttpPost("social-login")]
        public Task<IActionResult> SocialLogin([FromBody] AffiliateSocialLoginRequest request)
        {
            return handle(async () =>
            {
                var result = await _affiliateService.SocialLogin(request);
                if (result.RequiresEmailActivation)
                    return Accepted(new AffiliateActivationRequiredResponse
                    {
                        Email = result.Affiliate.Email,
                        ExternalLoginTicket = result.ExternalLoginTicket!
                    });

                return Ok(toLoginResponse((result.Token!, result.Affiliate)));
            });
        }

        [HttpGet("me")]
        [Authorize(AffiliateAuthentication.Policy)]
        public Task<IActionResult> GetMe()
        {
            return handle(async () => Ok(_mapper.Map<AffiliateResponse>(await _affiliateService.GetById(_identityHelper.UserId()))));
        }

        [HttpGet("referrals")]
        [Authorize(AffiliateAuthentication.Policy)]
        public Task<IActionResult> GetReferrals()
        {
            return handle(async () =>
            {
                var referredCustomers = await _affiliateService.GetReferredCustomers(_identityHelper.UserId());
                return Ok(_mapper.Map<List<ReferredCustomerResponse>>(referredCustomers));
            });
        }

        private AffiliateLoginResponse toLoginResponse((Token token, Affiliate affiliate) result)
        {
            var response = _mapper.Map<AffiliateLoginResponse>(result.affiliate);
            response.Token = result.token;
            return response;
        }

        private async Task<IActionResult> handle(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (BadRequestException e)
            {
                return BadRequest(new ErrorResponse(e.Message));
            }
            catch (NotFoundException e)
            {
                return NotFound(new ErrorResponse(e.Message));
            }
            catch (UnauthorizedException e)
            {
                return Unauthorized(new ErrorResponse(e.Message));
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Unexpected error on affiliate endpoint {Path}", Request.Path);
                return StatusCode(500, new ErrorResponse("Something went wrong on our side. Please try again in a few minutes."));
            }
        }
    }
}
