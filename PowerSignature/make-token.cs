using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

var userId = "9a5cd1d2-c10c-417c-bccc-4434f244850a";
var login = "admin";
var role = "admin";
var issuer = "PowerSignatureBack";
var audience = "PowerSignatureFront";
var key = "IWGwicv194WhXq9BgLy7znWdz9d7OB+PUnUV5GAM4Ro=";

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
var claims = new[]
{
    new Claim(JwtRegisteredClaimNames.Sub, userId),
    new Claim("login", login),
    new Claim(ClaimTypes.Role, role),
    new Claim(ClaimTypes.NameIdentifier, userId)
};

var token = new JwtSecurityToken(
    issuer: issuer,
    audience: audience,
    claims: claims,
    notBefore: DateTime.UtcNow.AddMinutes(-1),
    expires: DateTime.UtcNow.AddMinutes(30),
    signingCredentials: creds);

Console.Write(new JwtSecurityTokenHandler().WriteToken(token));
