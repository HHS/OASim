USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[WaitlistSnapshot]    Script Date: 7/31/2019 11:21:22 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[CandidateHLA] @wl_org varchar(2), @wl_date datetime
as

/*drop temp tables*/
if object_id('tempdb.dbo.#wlreg') is not null drop table #wlreg

/*create temp tables from audit tables*/
select wl_id
, wlreg_audit_id
, px_id
, wl_org
into #wlreg
from 
	(select wa.wl_id
	, wa.wlreg_audit_id
	, row_number()over(partition by wa.wl_id order by wa.chg_dt desc, wa.wlreg_audit_id desc) as RowNumber
	, wa.px_id
	, wa.chg_ty
	, wa.wl_org
	from dbo.wlreg_audit wa
	join dbo.wlreg_audit_thor wat on wa.wlreg_audit_id = wat.wlreg_audit_id
	where wa.chg_dt <= @wl_date)x
where RowNumber = 1
and wl_id not in (2427,100085,100113,100114,100115,100116,100117,100118,100119,100120,100186,100187,100188,100189,101830)
and chg_ty in ('A','B','J','M','T') --Add(A),BackDt(B),Adjust(J),Mod(M),Trans(T)
and wl_org = @wl_org



select wlreg_audit_id as cand_id
, locus as cand_locus
, antigen as antigen
from Gamgee1903.dbo.wlreg_audit_antigens
where wlreg_audit_id in 
	(select wlreg_audit_id
	from #wlreg)
and antigen_ty = 'U'
--and locus like '%dq%'

