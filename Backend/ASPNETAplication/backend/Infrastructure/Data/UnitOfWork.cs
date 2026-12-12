using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Infrastructure.Data;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw CreateConcurrencyException();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                  && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            var message = postgresException.ConstraintName switch
            {
                "IX_Users_Email" => "Аккаунт с этой почтой уже существует",
                "IX_MyProblems_UserId_ProblemId" => "Вы уже добавили эту задачу в свой архив",
                "IX_Pools_UserId_Name" => "Пул с таким названием уже существует",
                "IX_Contests_GroupId_Name" => "Контест с таким названием уже существует",
                "PK_UserToGroups" => "Вы уже состоите в этой группе",
                _ => null
            };

            if (message is not null)
                throw new RequestException(RequestError.Conflict, message);

            switch (postgresException.ConstraintName)
            {
                case "PK_PendingRegistrations":
                case "IX_UserLinks_UserId_Platform":
                case "IX_Problems_Platform_PlatformProblemId":
                case "PK_MyProblemToPools":
                case "PK_TagToPools":
                case "PK_TagToMyProblems":
                case "IX_Solutions_UserId_Platform_PlatformProblemId":
                    throw CreateConcurrencyException();
                default:
                    throw;
            }
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                  && postgresException.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            switch (postgresException.ConstraintName)
            {
                case "FK_Invitations_Groups_GroupId":
                case "FK_UserToGroups_Groups_GroupId":
                case "FK_Contests_Groups_GroupId":
                case "FK_TagToMyProblems_MyProblems_MyProblemId":
                case "FK_MyProblemToPools_MyProblems_MyProblemId":
                case "FK_MyProblemToPools_Pools_PoolId":
                case "FK_TagToPools_Pools_PoolId":
                    throw CreateConcurrencyException();
                default:
                    throw;
            }
        }
    }

    private static RequestException CreateConcurrencyException()
    {
        return new RequestException(
            RequestError.Conflict,
            "Данные были изменены другим запросом. Обновите страницу и повторите операцию",
            title: "Конфликт изменения данных");
    }
}