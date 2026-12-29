// ReSharper disable once UnusedVariable
const string test =
    """
    Grüß Gott,
    
    Bitte:
    
    {{~ for spools in order.spools ~}}
    {{spools.category}}:
    {{~ for spool in spools.spools ~}}
        {{spool.name}}:{{spool.amount}}
    {{~ end ~}}
    {{~ end ~}}
    
    Danke
    """;