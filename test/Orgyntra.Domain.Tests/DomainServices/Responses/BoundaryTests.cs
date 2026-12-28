using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Orgyntra.Entities.CommentTopics;
using Orgyntra.Entities.PendingResponses;
using Orgyntra.Entities.SurveyResults;
using Orgyntra.Entities.Surveys;
using Orgyntra.Repositories.PendingResponses;
using Shouldly;
using Xunit;

namespace Orgyntra.DomainServices.Responses;

/// <summary>The side that stores answers must not be able to learn whose they are.</summary>
public class BoundaryTests
{
    private const BindingFlags Everything = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly string[] AnswerSideNamespaces =
    [
        typeof(PendingResponse).Namespace!, typeof(SurveyResultGroup).Namespace!,
        typeof(IPendingResponseRepository).Namespace!, typeof(ResponseDesk).Namespace!
    ];

    /// <summary>What the answers' side may use of Orgyntra besides itself: the questions, and constants.</summary>
    private static readonly string[] Allowed =
        [.. AnswerSideNamespaces, typeof(Survey).Namespace!, "Orgyntra.Constants", "Orgyntra.Enums"];

    private static readonly Type[] AnswerSide = typeof(PendingResponse).Assembly.GetTypes()
        .Where(t => AnswerSideNamespaces.Contains(t.Namespace)).ToArray();

    [Fact]
    public void The_answers_side_refers_to_no_accounts_or_members()
    {
        string[] forbidden = ["Volo.Abp.Identity", "Volo.Abp.Users"];
        var used = AnswerSide.SelectMany(type => type.GetFields(Everything).Select(f => f.FieldType)
            .Concat(type.GetProperties(Everything).Select(p => p.PropertyType))
            .Concat(type.GetMethods(Everything).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)
                .Concat(m.GetMethodBody()?.LocalVariables.Select(v => v.LocalType) ?? [])))
            .Concat(type.GetConstructors(Everything).SelectMany(c => c.GetParameters().Select(p => p.ParameterType)))
            .SelectMany(Unfold).Select(t => (Holder: type.Name, Used: t.FullName ?? "")));

        used.Where(x => forbidden.Any(f => x.Used.StartsWith(f, StringComparison.Ordinal))
                        || x.Used.StartsWith("Orgyntra.", StringComparison.Ordinal)
                        && !Allowed.Any(a => x.Used.StartsWith(a + ".", StringComparison.Ordinal))).ShouldBeEmpty();
        AnswerSide.ShouldContain(typeof(SurveyComment));
    }

    [Theory]
    [InlineData(typeof(PendingResponse), "AnswersJson DepartmentId Id Pseudonym SurveyId TenantId")]
    [InlineData(typeof(SurveyResultGroup), "Department Id ResponseCount SurveyId TenantId")]
    [InlineData(typeof(SurveyTally), "Count GroupId Id Number OptionId QuestionId TenantId")]
    [InlineData(typeof(SurveyComment), "Id IsSorted QuestionId SurveyId TenantId Text")]
    [InlineData(typeof(CommentTopic), "CommentId Id Sentiment SurveyId TenantId Topic")]
    public void Stored_answers_hold_no_account_or_time(Type entity, string properties)
        => string.Join(' ', entity.GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal)).ShouldBe(properties);

    private static IEnumerable<Type> Unfold(Type type)
        => type.IsGenericType ? type.GetGenericArguments().SelectMany(Unfold).Append(type.GetGenericTypeDefinition())
            : type.HasElementType ? Unfold(type.GetElementType()!) : [type];
}
