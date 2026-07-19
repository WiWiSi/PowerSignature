namespace PowerSignature.Domain.Entities;

public class Microcontroller
{
    public Guid Id { get; set; }
    public byte[] Uid { get; set; } 
    public string Username { get; set; }
    public string Secret { get; set; }
    public string Topic { get; set; }
    
    
    public  Microcontroller()
    {
    }

    public Microcontroller(Guid id, byte[] uid, string username, string secret, string topic)
    {
        Id = id;
        Uid = uid;
        Username = username;
        Secret = secret;
        Topic = topic;
    }
}