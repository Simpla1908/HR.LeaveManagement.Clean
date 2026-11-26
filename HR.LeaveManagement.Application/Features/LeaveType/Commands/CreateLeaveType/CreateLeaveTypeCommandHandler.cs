using HR.LeaveManagement.Application.Common.Results;

using AutoMapper;
using FluentValidation;
using HR.LeaveManagement.Application.Contracts.Persistence;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;

public class CreateLeaveTypeCommandHandler
    : IRequestHandler<CreateLeaveTypeCommand, Result<int>>
{
    private readonly IMapper _mapper;
    private readonly ILeaveTypeRepository _leaveTypeRepository;
    private readonly IValidator<CreateLeaveTypeCommand> _validator;

    public CreateLeaveTypeCommandHandler(
        IMapper mapper,
        ILeaveTypeRepository leaveTypeRepository,
        IValidator<CreateLeaveTypeCommand> validator)
    {
        _mapper = mapper;
        _leaveTypeRepository = leaveTypeRepository;
        _validator = validator;
    }

    public async Task<Result<int>> Handle(
        CreateLeaveTypeCommand request,
        CancellationToken cancellationToken)
    {
        // Vérifier les données avant de lancer le traitement métier.
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<int>.Invalid(validationResult.Errors);
        }

        var leaveType = _mapper.Map<Domain.LeaveType>(request);

        await _leaveTypeRepository.CreateAsync(leaveType);

        return Result<int>.Success(leaveType.Id);
    }
}
