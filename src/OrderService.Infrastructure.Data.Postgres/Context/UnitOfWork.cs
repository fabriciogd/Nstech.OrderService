using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;

namespace OrderService.Infrastructure.Data.Postgres.Context;

internal sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Descarta o que estava rastreado: a nova tentativa precisa reler o estado atual do banco.
            context.ChangeTracker.Clear();

            throw new ConcurrencyConflictException();
        }
    }
}
