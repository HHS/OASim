USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[DonorsSnapshot]    Script Date: 7/31/2019 11:20:11 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[DonorHLA] @org varchar(4), @match_id varchar(7)
as

/*drop temp tables*/
if object_id('tempdb.dbo.#don_a1') is not null drop table #don_a1
if object_id('tempdb.dbo.#don_a2') is not null drop table #don_a2
if object_id('tempdb.dbo.#don_b1') is not null drop table #don_b1
if object_id('tempdb.dbo.#don_b2') is not null drop table #don_b2
if object_id('tempdb.dbo.#don_c1') is not null drop table #don_c1
if object_id('tempdb.dbo.#don_c2') is not null drop table #don_c2
if object_id('tempdb.dbo.#don_bw4') is not null drop table #don_bw4
if object_id('tempdb.dbo.#don_bw6') is not null drop table #don_bw6
if object_id('tempdb.dbo.#don_dr1') is not null drop table #don_dr1
if object_id('tempdb.dbo.#don_dr2') is not null drop table #don_dr2
if object_id('tempdb.dbo.#don_dr51_1') is not null drop table #don_dr51_1
if object_id('tempdb.dbo.#don_dr51_2') is not null drop table #don_dr51_2
if object_id('tempdb.dbo.#don_dr52_1') is not null drop table #don_dr52_1
if object_id('tempdb.dbo.#don_dr52_2') is not null drop table #don_dr52_2
if object_id('tempdb.dbo.#don_dr53_1') is not null drop table #don_dr53_1
if object_id('tempdb.dbo.#don_dr53_2') is not null drop table #don_dr53_2
if object_id('tempdb.dbo.#don_dq1') is not null drop table #don_dq1
if object_id('tempdb.dbo.#don_dq2') is not null drop table #don_dq2
if object_id('tempdb.dbo.#don_dp1') is not null drop table #don_dp1
if object_id('tempdb.dbo.#don_dp2') is not null drop table #don_dp2

select don_id
, 'A' as don_locus
, a1 as don_antigen
into #don_a1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'A' as don_locus
, a2 as don_antigen
into #don_a2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'B' as don_locus
, b1 as don_antigen
into #don_b1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'B' as don_locus
, b2 as don_antigen
into #don_b2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'C' as don_locus
, C1 as don_antigen
into #don_c1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'C' as don_locus
, C2 as don_antigen
into #don_c2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'BW4' as don_locus
, BW4 as don_antigen
into #don_bw4
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'BW6' as don_locus
, BW6 as don_antigen
into #don_bw6
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR' as don_locus
, dr1 as don_antigen
into #don_dr1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR' as don_locus
, dr2 as don_antigen
into #don_dr2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR51' as don_locus
, DR51 as don_antigen
into #don_dr51_1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR51' as don_locus
, dr51_2 as don_antigen
into #don_dr51_2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR52' as don_locus
, DR52 as don_antigen
into #don_dr52_1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR52' as don_locus
, dr52_2 as don_antigen
into #don_dr52_2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR53' as don_locus
, DR53 as don_antigen
into #don_dr53_1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DR53' as don_locus
, dr53_2 as don_antigen
into #don_dr53_2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DP' as don_locus
, DP1 as don_antigen
into #don_dp1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DP' as don_locus
, DP2 as don_antigen
into #don_dp2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DQ' as don_locus
, DQ1 as don_antigen
into #don_dq1
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select don_id
, 'DQ' as don_locus
, DQ2 as don_antigen
into #don_dq2
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select * from #don_a1 da1
union (select * from #don_a2)
union (select * from #don_b1)
union (select * from #don_b2)
union (select * from #don_c1)
union (select * from #don_c2)
union (select * from #don_bw4)
union (select * from #don_bw6)
union (select * from #don_dr1)
union (select * from #don_dr2)
union (select * from #don_dr51_1)
union (select * from #don_dr51_2)
union (select * from #don_dr52_1)
union (select * from #don_dr52_2)
union (select * from #don_dr53_1)
union (select * from #don_dr53_2)
union (select * from #don_dp1)
union (select * from #don_dp2)
union (select * from #don_dq1)
union (select * from #don_dq2)
