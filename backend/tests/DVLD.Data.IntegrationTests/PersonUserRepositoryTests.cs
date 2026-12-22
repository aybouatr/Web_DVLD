using DVLD.Data.Entities;
using DVLD.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DVLD.Data.IntegrationTests;

public class PersonUserRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public PersonUserRepositoryTests(PostgresFixture database) => _database = database;

    private static Person Person() => new()
    {
        NationalNO = Guid.NewGuid().ToString("N")[..20],
        FirstName = "Amine",
        LastName = "Bennani",
        DateOfBirth = new DateTime(1995, 6, 15, 0, 0, 0, DateTimeKind.Unspecified),
        Address = "10 Example Street",
        Phone = "0612345678",
        Gender = false,
        FK_NationalityCountry = 1
    };

    private static User User(Person person) => new()
    {
        Person = person,
        UserName = Guid.NewGuid().ToString("N"),
        PasswordHash = "test-hash",
        IsActive = true
    };

    [Fact]
    public async Task PersonCrud_PersistsDateGenderNullsAndUpdatesAcrossContexts()
    {
        var person = Person();
        await using (var context = _database.CreateContext())
        {
            var repository = new PersonRepository(context);
            repository.Add(person);
            await repository.SaveChangesAsync();
        }

        await using (var context = _database.CreateContext())
        {
            var repository = new PersonRepository(context);
            var stored = await repository.GetByIdAsync(person.Id);
            Assert.NotNull(stored);
            Assert.False(stored.Gender);
            Assert.Equal(person.DateOfBirth, stored.DateOfBirth);
            Assert.Null(stored.Email);
            Assert.Contains(await repository.GetAllAsync(), p => p.Id == person.Id);
            stored.Address = "Updated address";
            stored.Gender = true;
            await repository.SaveChangesAsync();
        }

        await using (var context = _database.CreateContext())
        {
            var repository = new PersonRepository(context);
            var stored = await repository.GetByIdAsync(person.Id);
            Assert.NotNull(stored);
            Assert.Equal("Updated address", stored.Address);
            Assert.True(stored.Gender);
            repository.Remove(stored);
            await repository.SaveChangesAsync();
        }

        await using var finalContext = _database.CreateContext();
        Assert.Null(await new PersonRepository(finalContext).GetByIdAsync(person.Id));
    }

    [Fact]
    public async Task UserQueries_LoadPerson_AndTrackedUpdatePersists()
    {
        var user = User(Person());
        await using (var context = _database.CreateContext())
        {
            context.Users.Add(user);
            await context.SaveChangesAsync();
        }

        await using (var context = _database.CreateContext())
        {
            var repository = new UserRepository(context);
            var stored = await repository.GetByIdAsync(user.Id);
            Assert.NotNull(stored);
            Assert.Equal("Amine", stored.Person.FirstName);
            Assert.Equal(user.PersonId, stored.Person.Id);
            Assert.Equal("Employee", stored.Role);
            Assert.Equal("Employee", (await repository.GetByUserNameAsync(user.UserName))!.Role);
            var listed = Assert.Single((await repository.GetAllAsync()).Where(u => u.Id == user.Id));
            Assert.Equal("Bennani", listed.Person.LastName);
            Assert.False(await repository.UserNameExistsAsync(user.UserName, user.Id));
            Assert.False(await repository.PersonHasUserAsync(user.PersonId, user.Id));
            Assert.True(await repository.PersonHasUserAsync(user.PersonId));
            stored.IsActive = false;
            stored.Role = "Admin";
            await repository.SaveChangesAsync();
        }

        await using var finalContext = _database.CreateContext();
        var updated = await new UserRepository(finalContext).GetByIdAsync(user.Id);
        Assert.False(updated!.IsActive);
        Assert.Equal("Admin", updated.Role);
    }

    [Fact]
    public async Task AddingUserWithNewPerson_SavesBothInOneCall()
    {
        var user = User(Person());
        await using (var context = _database.CreateContext())
        {
            var repository = new UserRepository(context);
            repository.Add(user);
            Assert.Equal(2, await repository.SaveChangesAsync());
        }

        await using var finalContext = _database.CreateContext();
        var stored = await new UserRepository(finalContext).GetByIdAsync(user.Id);
        Assert.NotNull(stored);
        Assert.True(stored.PersonId > 0);
        Assert.Equal(stored.PersonId, stored.Person.Id);
        Assert.Equal(user.Person.NationalNO, stored.Person.NationalNO);
        Assert.Equal(1, await finalContext.People.CountAsync(p => p.NationalNO == user.Person.NationalNO));
    }

    [Fact]
    public async Task AddingUserWithPersonFoundByNationalNo_ReusesTrackedPerson()
    {
        var person = Person();
        await using (var context = _database.CreateContext())
        {
            context.People.Add(person);
            await context.SaveChangesAsync();
        }

        int userId;
        await using (var context = _database.CreateContext())
        {
            var people = new PersonRepository(context);
            var existing = await people.GetByNationalNoAsync(person.NationalNO);
            Assert.NotNull(existing);
            Assert.Equal(EntityState.Unchanged, context.Entry(existing).State);
            Assert.Null(await people.GetByNationalNoAsync(Guid.NewGuid().ToString("N")));

            var user = User(existing);
            var users = new UserRepository(context);
            users.Add(user);
            Assert.Equal(1, await users.SaveChangesAsync());
            userId = user.Id;
        }

        await using var finalContext = _database.CreateContext();
        Assert.Equal(person.Id, (await new UserRepository(finalContext).GetByIdAsync(userId))!.PersonId);
        Assert.Equal(1, await finalContext.People.CountAsync(p => p.NationalNO == person.NationalNO));
    }

    [Fact]
    public async Task Database_RejectsDuplicateNationalNumber()
    {
        var first = Person();
        await using (var context = _database.CreateContext())
        {
            context.People.Add(first);
            await context.SaveChangesAsync();
        }

        await using var duplicateContext = _database.CreateContext();
        var duplicate = Person();
        duplicate.NationalNO = first.NationalNO;
        duplicateContext.People.Add(duplicate);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
        Assert.Equal("IX_People_NationalNo", Assert.IsType<PostgresException>(exception.InnerException).ConstraintName);
    }

    [Fact]
    public async Task Database_RejectsDuplicateUserName()
    {
        var first = User(Person());
        await using (var context = _database.CreateContext())
        {
            context.Users.Add(first);
            await context.SaveChangesAsync();
        }

        await using var duplicateContext = _database.CreateContext();
        var duplicate = User(Person());
        duplicate.UserName = first.UserName;
        duplicateContext.Users.Add(duplicate);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
        Assert.Equal("IX_Users_UserName", Assert.IsType<PostgresException>(exception.InnerException).ConstraintName);

        // A failed user insert must also roll back the new person inserted in the same save.
        await using var finalContext = _database.CreateContext();
        Assert.False(await finalContext.People.AnyAsync(p => p.NationalNO == duplicate.Person.NationalNO));
    }

    [Fact]
    public async Task Database_RejectsSecondUserForSamePerson_AcrossContexts()
    {
        var first = User(Person());
        await using (var context = _database.CreateContext())
        {
            context.Users.Add(first);
            await context.SaveChangesAsync();
        }

        await using var duplicateContext = _database.CreateContext();
        duplicateContext.Users.Add(new User
        {
            PersonId = first.PersonId,
            UserName = Guid.NewGuid().ToString("N"),
            PasswordHash = "test-hash"
        });
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
        Assert.Equal("IX_Users_PersonID", Assert.IsType<PostgresException>(exception.InnerException).ConstraintName);
    }

    [Fact]
    public async Task DeletingReferencedPerson_IsBlocked_AndDeletingUserKeepsPerson()
    {
        var user = User(Person());
        await using (var context = _database.CreateContext())
        {
            context.Users.Add(user);
            await context.SaveChangesAsync();
        }

        // Load only the person to exercise PostgreSQL's FK protection.
        await using (var context = _database.CreateContext())
        {
            var repository = new PersonRepository(context);
            repository.Remove((await repository.GetByIdAsync(user.PersonId))!);
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation,
                Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        await using (var context = _database.CreateContext())
        {
            var repository = new UserRepository(context);
            repository.Remove((await repository.GetByIdAsync(user.Id))!);
            await repository.SaveChangesAsync();
        }

        await using var finalContext = _database.CreateContext();
        Assert.NotNull(await new PersonRepository(finalContext).GetByIdAsync(user.PersonId));
        Assert.Null(await new UserRepository(finalContext).GetByIdAsync(user.Id));
    }
}
