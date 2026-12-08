
namespace TaskTracker.Application.Features.Shared;

public interface ITaskItemRepository
{
    string FilePath { get; }
    Task<ErrorOr<TaskItem>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ErrorOr<List<TaskItem>>> GetAllAsync(TaskFilter filter, CancellationToken cancellationToken = default);
    Task<ErrorOr<List<TaskItem>>> GetByFilterAsync(TaskFilter filter, CancellationToken cancellationToken = default);
    Task<ErrorOr<TaskItem>> AddAsync(TaskItem taskItem, CancellationToken cancellationToken = default);
    Task<ErrorOr<Updated>> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken = default);
    Task<ErrorOr<Deleted>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}