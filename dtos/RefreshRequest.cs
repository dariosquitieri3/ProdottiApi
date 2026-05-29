// Dtos/RefreshRequest.cs 

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;


public record RefreshRequest(string RefreshToken);



