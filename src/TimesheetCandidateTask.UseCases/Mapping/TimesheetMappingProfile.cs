using AutoMapper;
using TimesheetCandidateTask.Contracts;
using TimesheetCandidateTask.Domain;

namespace TimesheetCandidateTask.UseCases.Mapping;

public sealed class TimesheetMappingProfile : Profile
{
    public TimesheetMappingProfile()
    {
        CreateMap<SaveTimesheetDayRequest, TimesheetDay>()
            .ForMember(day => day.Id, option => option.Ignore())
            .ForMember(day => day.TimesheetLineId, option => option.Ignore())
            .ForMember(day => day.Date, option => option.MapFrom(source => source.Date.Date));

        CreateMap<SaveTimesheetLineRequest, TimesheetLine>()
            .ForMember(line => line.Id, option => option.Ignore())
            .ForMember(line => line.TimesheetId, option => option.Ignore());

        CreateMap<AddTimesheetLineRequest, TimesheetLine>()
            .ForMember(line => line.Id, option => option.Ignore())
            .ForMember(line => line.TimesheetId, option => option.Ignore());

        CreateMap<TimesheetDay, TimesheetDayResponse>();

        CreateMap<TimesheetLine, TimesheetLineResponse>()
            .ForCtorParam("Totals", option => option.MapFrom(line => TimesheetCalculator.Calculate(line)))
            .ForCtorParam("Days", option => option.MapFrom(line => line.Days.OrderBy(day => day.Date)));

        CreateMap<Timesheet, TimesheetResponse>()
            .ForCtorParam("Lines", option => option.MapFrom(timesheet => timesheet.Lines.OrderBy(line => line.Id)));
    }
}
