namespace DVLD.Data.Entities;

//  "UserID" SERIAL NOT NULL,
//     "PersonID" INTEGER NOT NULL,
//     "UserName" VARCHAR(20) NOT NULL,
//     "Password" VARCHAR(20) NOT NULL,
//     "IsActive" BOOLEAN NOT NULL DEFAULT TRUE

public class User
{
    public int Id { get; set; }
    public string UserName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;
    public bool IsActive { get; set; } = true;

}