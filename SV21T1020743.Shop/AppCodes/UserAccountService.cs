public static class UserAccountService
{
    public static bool Authorize(string username, string password)
    {
        // Ở đây bạn viết code check database. 
        // Tạm thời để test, bạn có thể cho nó luôn return true hoặc check cứng:
        if (username == "admin@gmail.com" && password == "123456")
            return true;

        return false;
    }
}